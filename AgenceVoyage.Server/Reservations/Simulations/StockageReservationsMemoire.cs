using AgenceVoyage.Shared;
using AgenceVoyage.Server.Reservations.Models;
using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Server.Reservations.Simulations;

/// <summary>Stockage des réservations en mémoire, en attendant les tables du Membre A.</summary>
public class StockageReservationsMemoire : IStockageReservations
{
    private readonly object _verrou = new();
    private readonly List<Reservation> _reservations = new();
    private int _prochainId = 1;

    public Task<Reservation> AjouterAsync(Reservation reservation)
    {
        lock (_verrou)
        {
            reservation.Id = _prochainId++;
            reservation.Reference = $"HV-{reservation.DateCreation:yyyy}-{reservation.Id:D6}";
            _reservations.Add(reservation);
            return Task.FromResult(reservation);
        }
    }

    public Task<Reservation?> ObtenirAsync(int id)
    {
        lock (_verrou)
        {
            return Task.FromResult(_reservations.FirstOrDefault(r => r.Id == id));
        }
    }

    public Task<IReadOnlyList<Reservation>> ListerParClientAsync(int clientId)
    {
        lock (_verrou)
        {
            IReadOnlyList<Reservation> liste = _reservations.Where(r => r.ClientId == clientId).ToList();
            return Task.FromResult(liste);
        }
    }

    public Task<IReadOnlyList<Reservation>> ListerEnAttenteAsync()
    {
        lock (_verrou)
        {
            IReadOnlyList<Reservation> liste = _reservations
                .Where(r => r.Statut == StatutReservation.EnAttente)
                .ToList();
            return Task.FromResult(liste);
        }
    }

    public Task MettreAJourAsync(Reservation reservation)
    {
        lock (_verrou)
        {
            int index = _reservations.FindIndex(r => r.Id == reservation.Id);
            if (index >= 0)
                _reservations[index] = reservation;

            return Task.CompletedTask;
        }
    }
}