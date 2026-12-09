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
    private const string CleDeDeveloppement = "cle-de-developpement-billets-2026-a-changer";

    public static IServiceCollection AddModulePaiement(this IServiceCollection services,
        IConfiguration configuration, IHostEnvironment environnement)
    {
        // Clé qui signe les QR codes : elle vient des secrets utilisateur ou des variables
        // d'environnement, jamais de GitHub. La clé de secours n'est acceptée qu'en développement.
        string? cle = configuration["Billets:CleQr"];
        if (string.IsNullOrWhiteSpace(cle))
        {
            if (!environnement.IsDevelopment())
                throw new InvalidOperationException(
                    "Billets:CleQr est absente. Définissez-la (secret utilisateur ou variable d'environnement Billets__CleQr).");
            cle = CleDeDeveloppement;
        }

        services.AddSingleton(new GenerateurBillet(cle));
        services.AddSingleton(sp => new ValidateurBillet(
            sp.GetRequiredService<GenerateurBillet>(),
            sp.GetRequiredService<TimeProvider>()));

        services.AddSingleton<RegistreFinances>();
        services.AddSingleton<IPasserellePaiement, SimulateurPaiement>();
        services.AddSingleton<IConfirmationReservation, ConfirmationReservationModuleC>();
        services.AddSingleton<ServiceFinances>();

        // Remplace les simulations du module C (la dernière déclaration est celle utilisée)
        services.AddSingleton<IPaiementService, PaiementServiceModuleD>();
        services.AddSingleton<IRemboursementService, RemboursementServiceModuleD>();

        return services;
    }
}
