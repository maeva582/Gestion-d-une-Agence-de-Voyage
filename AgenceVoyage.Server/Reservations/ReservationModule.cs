using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Server.Reservations.Simulations;
using AgenceVoyage.Shared.Reservations.Contrats;

namespace AgenceVoyage.Server.Reservations;

/// <summary>
/// Enregistre tous les services du module Réservation.
/// Quand les modules A, B et D seront prêts, il suffira de remplacer les classes « Simule »
/// et « Memoire » ci-dessous par les vraies implémentations.
/// </summary>
public static class ReservationModule
{
    public static IServiceCollection AddModuleReservation(this IServiceCollection services)
    {
        // Horloge
        services.AddSingleton<IHorloge, HorlogeSysteme>();

        // Services des autres modules (simulés pour l'instant)
        services.AddSingleton<IDepartService, DepartServiceSimule>();          // Module B
        services.AddSingleton<IPromotionService, PromotionServiceSimule>();    // Module A
        services.AddSingleton<IContexteUtilisateur, ContexteUtilisateurSimule>(); // Module A
        services.AddSingleton<IPaiementService, PaiementServiceSimule>();      // Module D
        services.AddSingleton<IRemboursementService, RemboursementServiceSimule>(); // Module D
        services.AddSingleton<INotificationService, NotificationServiceSimule>();   // Module D

        // Stockage (en mémoire, en attendant les tables du Membre A)
        services.AddSingleton<IStockageBlocages, StockageBlocagesMemoire>();
        services.AddSingleton<IStockageReservations, StockageReservationsMemoire>();
        services.AddSingleton<IStockageListeAttente, StockageListeAttenteMemoire>();
        services.AddSingleton<IStockageAvis, StockageAvisMemoire>();
        services.AddSingleton<IStockagePassagersFrequents, StockagePassagersFrequentsMemoire>();

        // Services du module Réservation
        services.AddSingleton<ServiceSieges>();
        services.AddSingleton<ServiceListeAttente>();
        services.AddSingleton<ServiceReservations>();
        services.AddSingleton<ServiceRechercheVoyage>();
        services.AddSingleton<ServiceAvis>();
        services.AddSingleton<ServicePassagersFrequents>();

        // Expiration automatique des réservations non payées
        services.AddHostedService<ExpirationReservationsService>();

        return services;
    }
}
