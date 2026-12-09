using AgenceVoyage.Shared.Reservations.Contrats;

namespace AgenceVoyage.Server.Reservations.Simulations;

/// <summary>Fausse version du service de promotions du module A.</summary>
public class PromotionServiceSimule : IPromotionService
{
    private static readonly Dictionary<string, int> Codes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BIENVENUE10"] = 10,
        ["HORIZON20"] = 20
    };

    public Task<PromotionDto?> ValiderCodeAsync(string code)
    {
        if (!string.IsNullOrWhiteSpace(code) && Codes.TryGetValue(code.Trim(), out int pourcentage))
        {
            return Task.FromResult<PromotionDto?>(new PromotionDto
            {
                Code = code.Trim().ToUpperInvariant(),
                Pourcentage = pourcentage
            });
        }

        return Task.FromResult<PromotionDto?>(null);
    }
}

/// <summary>Faux utilisateur connecté : le client numéro 1.</summary>
public class ContexteUtilisateurSimule : IContexteUtilisateur
{
    public int? ClientId => 1;
}