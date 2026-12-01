using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AgenceVoyage.Server.Reservations.Services;

/// <summary>
/// Tâche de fond : toutes les minutes, passe à « Expirée » les réservations dont les 30 minutes
/// de paiement sont écoulées, et prévient la liste d'attente quand des places se libèrent.
/// </summary>
public class ExpirationReservationsService : BackgroundService
{
    private readonly ServiceReservations _reservations;
    private readonly ILogger<ExpirationReservationsService> _logger;

    public ExpirationReservationsService(ServiceReservations reservations,
        ILogger<ExpirationReservationsService> logger)
    {
        _reservations = reservations;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var minuteur = new PeriodicTimer(TimeSpan.FromMinutes(1));

        try
        {
            while (await minuteur.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    int expirees = await _reservations.ExpirerReservationsAsync();

                    if (expirees > 0)
                        _logger.LogInformation("{Nombre} réservation(s) expirée(s).", expirees);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur pendant l'expiration des réservations.");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Arrêt normal du serveur
        }
    }
}
