using AgenceVoyage.Server.Reservations.Models;
using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Server.Reservations.Services;

/// <summary>
/// Liste d'attente d'un départ complet, et notification quand une place se libère.
/// L'envoi réel de la notification est fait par le module D (INotificationService).
/// </summary>
public class ServiceListeAttente
{
    public const int NombreMaxPlaces = 20;

    private readonly IDepartService _departService;
    private readonly ServiceSieges _serviceSieges;
    private readonly IContexteUtilisateur _contexte;
    private readonly IStockageListeAttente _stockage;
    private readonly INotificationService _notifications;
    private readonly IHorloge _horloge;

    public ServiceListeAttente(
        IDepartService departService,
        ServiceSieges serviceSieges,
        IContexteUtilisateur contexte,
        IStockageListeAttente stockage,
        INotificationService notifications,
        IHorloge horloge)
    {
        _departService = departService;
        _serviceSieges = serviceSieges;
        _contexte = contexte;
        _stockage = stockage;
        _notifications = notifications;
        _horloge = horloge;
    }

    /// <summary>Inscrit le client sur la liste d'attente d'un départ qui n'a pas assez de places libres.</summary>
    public async Task<ResultatOperationDto> InscrireAsync(InscriptionListeAttenteDto demande)
    {
        ArgumentNullException.ThrowIfNull(demande);

        if (_contexte.ClientId is not int clientId)
            return Echec("Vous devez être connecté.");

        if (demande.NombrePlaces < 1 || demande.NombrePlaces > NombreMaxPlaces)
            return Echec($"Le nombre de places doit être entre 1 et {NombreMaxPlaces}.");

        var depart = await _departService.ObtenirAsync(demande.DepartId);

        if (depart is null)
            return Echec("Ce départ n'existe pas.");

        var maintenant = _horloge.Maintenant;

        if (depart.DateHeureDepart <= maintenant)
            return Echec("Ce départ est déjà parti.");

        var plan = await _serviceSieges.ObtenirPlanAsync(depart.Id);
        int libres = plan.Count(s => s.Etat == EtatSiege.Libre);

        if (libres >= demande.NombrePlaces)
            return Echec("Des places sont encore disponibles pour ce départ : vous pouvez réserver directement.");

        var existantes = await _stockage.ListerParClientAsync(clientId);

        if (existantes.Any(i => i.DepartId == depart.Id && i.Statut == StatutListeAttente.EnAttente))
            return Echec("Vous êtes déjà sur la liste d'attente de ce départ.");

        await _stockage.AjouterAsync(new InscriptionListeAttente
        {
            ClientId = clientId,
            DepartId = depart.Id,
            NombrePlaces = demande.NombrePlaces,
            DateInscription = maintenant,
            Statut = StatutListeAttente.EnAttente,
            VilleDepart = depart.VilleDepart,
            VilleArrivee = depart.VilleArrivee,
            DateHeureDepart = depart.DateHeureDepart
        });

        return new ResultatOperationDto
        {
            Succes = true,
            Message = "Vous êtes inscrit sur la liste d'attente. Vous serez prévenu dès qu'une place se libère."
        };
    }

    public async Task<IReadOnlyList<ListeAttenteDto>> ListerMesInscriptionsAsync()
    {
        if (_contexte.ClientId is not int clientId)
            return new List<ListeAttenteDto>();

        var inscriptions = await _stockage.ListerParClientAsync(clientId);

        return inscriptions
            .Where(i => i.Statut != StatutListeAttente.Annulee)
            .OrderByDescending(i => i.DateInscription)
            .ThenByDescending(i => i.Id)
            .Select(i => new ListeAttenteDto
            {
                Id = i.Id,
                DepartId = i.DepartId,
                NombrePlaces = i.NombrePlaces,
                DateInscription = i.DateInscription,
                Statut = i.Statut,
                VilleDepart = i.VilleDepart,
                VilleArrivee = i.VilleArrivee,
                DateHeureDepart = i.DateHeureDepart
            })
            .ToList();
    }

    /// <summary>Retire le client de la liste d'attente.</summary>
    public async Task<ResultatOperationDto> QuitterAsync(int inscriptionId)
    {
        if (_contexte.ClientId is not int clientId)
            return Echec("Vous devez être connecté.");

        var inscription = await _stockage.ObtenirAsync(inscriptionId);

        if (inscription is null || inscription.ClientId != clientId || inscription.Statut == StatutListeAttente.Annulee)
            return Echec("Inscription introuvable.");

        inscription.Statut = StatutListeAttente.Annulee;
        await _stockage.MettreAJourAsync(inscription);

        return new ResultatOperationDto { Succes = true, Message = "Vous avez quitté la liste d'attente." };
    }

    /// <summary>
    /// À appeler quand des sièges se libèrent (annulation, expiration, changement de siège).
    /// Prévient, dans l'ordre d'inscription, les clients dont le nombre de places est maintenant disponible.
    /// Retourne le nombre de clients prévenus.
    /// </summary>
    public async Task<int> NotifierSiPlacesAsync(int departId)
    {
        var plan = await _serviceSieges.ObtenirPlanAsync(departId);
        int libres = plan.Count(s => s.Etat == EtatSiege.Libre);

        var enAttente = await _stockage.ListerEnAttenteParDepartAsync(departId);
        int notifies = 0;

        foreach (var inscription in enAttente.OrderBy(i => i.DateInscription).ThenBy(i => i.Id))
        {
            if (libres < inscription.NombrePlaces)
                continue;

            await _notifications.NotifierAsync(
                inscription.ClientId,
                "PlaceDisponible",
                $"Des places se sont libérées pour le départ {inscription.VilleDepart} → {inscription.VilleArrivee} " +
                $"du {inscription.DateHeureDepart:dd/MM/yyyy HH:mm}. Réservez vite !");

            inscription.Statut = StatutListeAttente.Notifie;
            await _stockage.MettreAJourAsync(inscription);

            libres -= inscription.NombrePlaces;
            notifies++;
        }

        return notifies;
    }

    private static ResultatOperationDto Echec(string message) =>
        new() { Succes = false, Message = message };
}
