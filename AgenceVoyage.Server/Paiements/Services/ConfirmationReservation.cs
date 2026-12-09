using AgenceVoyage.Server.Reservations.Services;

namespace AgenceVoyage.Server.Paiements.Services;

/// <summary>
/// Ce dont le module D a besoin du module C : confirmer une réservation une fois payée.
/// Une interface permet de tester l'encaissement sans démarrer tout le module C.
/// </summary>
public interface IConfirmationReservation
{
    Task<(bool Succes, string Message)> ConfirmerAsync(int reservationId);
}

/// <summary>Version réelle : appelle le service de réservation du module C.</summary>
public class ConfirmationReservationModuleC : IConfirmationReservation
{
    private readonly ServiceReservations _reservations;

    public ConfirmationReservationModuleC(ServiceReservations reservations)
    {
        _reservations = reservations;
    }

    public async Task<(bool Succes, string Message)> ConfirmerAsync(int reservationId)
    {
        var resultat = await _reservations.ConfirmerPaiementAsync(reservationId);
        return (resultat.Succes, resultat.Message);
    }
}
