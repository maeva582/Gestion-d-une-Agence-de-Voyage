using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Shared.Reservations.Dtos;

namespace AgenceVoyage.Server.Reservations.Services;

/// <summary>
/// Recherche de voyages : vérifie les critères du client, interroge le module B
/// (via IDepartService) et prépare les résultats pour l'affichage.
/// </summary>
public class ServiceRechercheVoyage
{
    public const int NombreMaxPassagers = 20;

    private readonly IDepartService _departService;
    private readonly IHorloge _horloge;

    public ServiceRechercheVoyage(IDepartService departService, IHorloge horloge)
    {
        _departService = departService;
        _horloge = horloge;
    }

    public async Task<ResultatRechercheDto> RechercherAsync(CritereRechercheDto critere)
    {
        ArgumentNullException.ThrowIfNull(critere);

        var resultat = new ResultatRechercheDto();
        var maintenant = _horloge.Maintenant;

        // 1. Vérification des critères
        bool departRenseigne = !string.IsNullOrWhiteSpace(critere.VilleDepart);
        bool arriveeRenseignee = !string.IsNullOrWhiteSpace(critere.VilleArrivee);

        if (!departRenseigne)
            resultat.Erreurs.Add("La ville de départ est obligatoire.");

        if (!arriveeRenseignee)
            resultat.Erreurs.Add("La ville d'arrivée est obligatoire.");

        if (departRenseigne && arriveeRenseignee &&
            string.Equals(critere.VilleDepart.Trim(), critere.VilleArrivee.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            resultat.Erreurs.Add("La ville d'arrivée doit être différente de la ville de départ.");
        }

        if (critere.Date < DateOnly.FromDateTime(maintenant))
            resultat.Erreurs.Add("La date du voyage ne peut pas être dans le passé.");

        if (critere.NombrePlaces < 1 || critere.NombrePlaces > NombreMaxPassagers)
            resultat.Erreurs.Add($"Le nombre de passagers doit être entre 1 et {NombreMaxPassagers}.");

        if (!resultat.EstValide)
            return resultat;

        // 2. Demande des départs au module B (avec des villes nettoyées)
        var critereNettoye = new CritereRechercheDto
        {
            VilleDepart = critere.VilleDepart.Trim(),
            VilleArrivee = critere.VilleArrivee.Trim(),
            Date = critere.Date,
            NombrePlaces = critere.NombrePlaces,
            TypeDeBus = critere.TypeDeBus
        };

        var departs = await _departService.RechercherAsync(critereNettoye);

        // 3. Préparation de l'affichage : on retire les départs déjà partis et on trie
        resultat.Departs = departs
            .Where(d => d.DateHeureDepart > maintenant)
            .OrderBy(d => d.DateHeureDepart)
            .Select(d => new DepartResultatDto
            {
                Depart = d,
                EstComplet = d.PlacesRestantes <= 0,
                PlacesSuffisantes = d.PlacesRestantes >= critere.NombrePlaces
            })
            .ToList();

        return resultat;
    }
}