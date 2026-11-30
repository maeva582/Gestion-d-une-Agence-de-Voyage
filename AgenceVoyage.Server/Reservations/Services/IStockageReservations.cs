using AgenceVoyage.Server.Reservations.Models;

namespace AgenceVoyage.Server.Reservations.Services;

/// <summary>
/// Là où les réservations sont enregistrées. Aujourd'hui : une version en mémoire.
/// Plus tard : une version base de données (tables fournies par le Membre A).
/// </summary>
public interface IStockageReservations
{
    /// <summary>Enregistre la réservation, lui donne un identifiant et une référence.</summary>
    Task<Reservation> AjouterAsync(Reservation reservation);

    Task<Reservation?> ObtenirAsync(int id);

    Task<IReadOnlyList<Reservation>> ListerParClientAsync(int clientId);

    /// <summary>Les réservations au statut « En attente de paiement ».</summary>
    Task<IReadOnlyList<Reservation>> ListerEnAttenteAsync();

    Task MettreAJourAsync(Reservation reservation);
}