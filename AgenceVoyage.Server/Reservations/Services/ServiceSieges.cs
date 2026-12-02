using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Server.Reservations.Services;

/// <summary>
/// Gère l'état des sièges d'un départ : plan, blocage temporaire de 30 minutes,
/// confirmation après paiement, libération.
/// </summary>
public class ServiceSieges
{
    public static readonly TimeSpan DureeBlocage = TimeSpan.FromMinutes(30);

    private readonly IDepartService _departService;
    private readonly IStockageBlocages _stockage;
    private readonly IHorloge _horloge;

    public ServiceSieges(IDepartService departService, IStockageBlocages stockage, IHorloge horloge)
    {
        _departService = departService;
        _stockage = stockage;
        _horloge = horloge;
    }

    /// <summary>
    /// Plan du bus avec l'état de chaque siège. Si on connaît le client, on indique
    /// quels sièges bloqués sont les siens.
    /// </summary>
    public async Task<IReadOnlyList<SiegeEtatDto>> ObtenirPlanAsync(int departId, int? clientId = null)
    {
        var sieges = await _departService.ObtenirSiegesAsync(departId);
        var actifs = await _stockage.ListerActifsAsync(departId, _horloge.Maintenant);
        var parSiege = actifs.ToDictionary(b => b.SiegeId);

        return sieges.Select(siege =>
        {
            var etat = EtatSiege.Libre;
            bool bloqueParLeClient = false;

            if (parSiege.TryGetValue(siege.Id, out var blocage))
            {
                etat = blocage.EstConfirme ? EtatSiege.Occupe : EtatSiege.Bloque;
                bloqueParLeClient = etat == EtatSiege.Bloque && clientId.HasValue && blocage.ClientId == clientId.Value;
            }

            return new SiegeEtatDto
            {
                SiegeId = siege.Id,
                Numero = siege.Numero,
                Rangee = siege.Rangee,
                Colonne = siege.Colonne,
                Etat = etat,
                BloqueParLeClient = bloqueParLeClient
            };
        }).ToList();
    }

    /// <summary>Bloque les sièges pendant 30 minutes. Tout ou rien.</summary>
    public async Task<ResultatBlocageDto> BloquerAsync(int departId, int clientId, IEnumerable<int> siegeIds)
    {
        var resultat = new ResultatBlocageDto();
        var ids = (siegeIds ?? Enumerable.Empty<int>()).Distinct().ToList();

        if (ids.Count == 0)
        {
            resultat.Erreurs.Add("Sélectionnez au moins un siège.");
            return resultat;
        }

        var maintenant = _horloge.Maintenant;
        var depart = await _departService.ObtenirAsync(departId);

        if (depart is null)
        {
            resultat.Erreurs.Add("Ce départ n'existe pas.");
            return resultat;
        }

        if (depart.DateHeureDepart <= maintenant)
        {
            resultat.Erreurs.Add("Ce départ est déjà parti.");
            return resultat;
        }

        var sieges = await _departService.ObtenirSiegesAsync(departId);
        var siegesDuBus = sieges.Select(s => s.Id).ToHashSet();

        if (ids.Any(id => !siegesDuBus.Contains(id)))
        {
            resultat.Erreurs.Add("Un ou plusieurs sièges n'existent pas dans ce bus.");
            return resultat;
        }

        var expireLe = maintenant + DureeBlocage;
        var conflits = await _stockage.TenterBloquerAsync(departId, clientId, ids, maintenant, expireLe);

        if (conflits.Count > 0)
        {
            resultat.SiegesRefuses = conflits.ToList();
            resultat.Erreurs.Add("Certains sièges ne sont plus disponibles. Choisissez-en d'autres.");
            return resultat;
        }

        resultat.SiegesBloques = ids;
        resultat.ExpireLe = expireLe;
        return resultat;
    }

    /// <summary>
    /// À appeler quand le paiement est confirmé (module D) : les sièges deviennent occupés.
    /// Retourne false si le délai de 30 minutes était dépassé.
    /// </summary>
    public Task<bool> ConfirmerAsync(int departId, int clientId, IEnumerable<int> siegeIds) =>
        _stockage.ConfirmerAsync(departId, clientId, siegeIds.Distinct().ToList(), _horloge.Maintenant);

    /// <summary>Libère les sièges du client (annulation de la réservation).</summary>
    public Task LibererAsync(int departId, int clientId, IEnumerable<int> siegeIds) =>
        _stockage.LibererAsync(departId, clientId, siegeIds.Distinct().ToList());

    /// <summary>Nettoyage des blocages expirés, à lancer régulièrement par une tâche de fond.</summary>
    public Task<int> PurgerExpiresAsync() => _stockage.PurgerExpiresAsync(_horloge.Maintenant);
}