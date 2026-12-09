using AgenceVoyage.Server.Paiements.Services;
using AgenceVoyage.Shared.Reservations.Contrats;

namespace AgenceVoyage.Server.Paiements;

/// <summary>
/// Enregistre tous les services du module D (paiements, remboursements, billets).
/// À appeler APRÈS AddModuleReservation() : les vraies classes du module D
/// remplacent alors les simulations PaiementServiceSimule et RemboursementServiceSimule du module C.
/// </summary>
public static class ModulePaiement
{
    public static IServiceCollection AddModulePaiement(this IServiceCollection services, IConfiguration configuration)
    {
        // Clé qui signe les QR codes. En production, elle doit venir de la configuration (jamais de Git).
        string cle = configuration["Billets:CleQr"] ?? "cle-de-developpement-billets-2026-a-changer";

        services.AddSingleton(new GenerateurBillet(cle));
        services.AddSingleton(sp => new ValidateurBillet(
            sp.GetRequiredService<GenerateurBillet>(),
            sp.GetRequiredService<TimeProvider>()));

        services.AddSingleton<RegistreFinances>();
        services.AddSingleton<ServiceFinances>();
        services.AddSingleton<IPasserellePaiement, SimulateurPaiement>();

        // Remplace les simulations du module C (la dernière déclaration est celle utilisée)
        services.AddSingleton<IPaiementService, PaiementServiceModuleD>();
        services.AddSingleton<IRemboursementService, RemboursementServiceModuleD>();

        return services;
    }
}
