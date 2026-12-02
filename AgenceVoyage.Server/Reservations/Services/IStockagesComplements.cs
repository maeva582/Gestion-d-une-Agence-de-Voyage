using AgenceVoyage.Server.Reservations.Models;

namespace AgenceVoyage.Server.Reservations.Services;

/// <summary>Enregistrement de la liste d'attente (version mémoire aujourd'hui, base de données plus tard).</summary>
public interface IStockageListeAttente
{
    Task<InscriptionListeAttente> AjouterAsync(InscriptionListeAttente inscription);
    Task<InscriptionListeAttente?> ObtenirAsync(int id);
    Task<IReadOnlyList<InscriptionListeAttente>> ListerParClientAsync(int clientId);

    /// <summary>Les inscriptions encore « en attente » d'un départ.</summary>
    Task<IReadOnlyList<InscriptionListeAttente>> ListerEnAttenteParDepartAsync(int departId);

    Task MettreAJourAsync(InscriptionListeAttente inscription);
}

/// <summary>Enregistrement des avis.</summary>
public interface IStockageAvis
{
    Task<Avis> AjouterAsync(Avis avis);
    Task<IReadOnlyList<Avis>> ListerParClientAsync(int clientId);
    Task<Avis?> ObtenirParReservationAsync(int reservationId);
}

/// <summary>Enregistrement des passagers fréquents.</summary>
public interface IStockagePassagersFrequents
{
    Task<PassagerFrequent> AjouterAsync(PassagerFrequent passager);
    Task<IReadOnlyList<PassagerFrequent>> ListerParClientAsync(int clientId);

    /// <summary>Supprime le passager s'il appartient bien à ce client. Retourne false sinon.</summary>
    Task<bool> SupprimerAsync(int clientId, int id);
}
