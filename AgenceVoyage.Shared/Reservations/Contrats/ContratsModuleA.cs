namespace AgenceVoyage.Shared.Reservations.Contrats;

/// <summary>Code promotionnel valide, fourni par le module A.</summary>
public class PromotionDto
{
    public string Code { get; set; } = string.Empty;
    public int Pourcentage { get; set; }
}

/// <summary>Ce que le module Réservation attend du module A au sujet des promotions.</summary>
public interface IPromotionService
{
    /// <summary>Retourne la promotion si le code est valide (existant et non expiré), sinon null.</summary>
    Task<PromotionDto?> ValiderCodeAsync(string code);
}

/// <summary>Donne le client actuellement connecté (module A : authentification).</summary>
public interface IContexteUtilisateur
{
    /// <summary>Identifiant du client connecté, ou null si personne n'est connecté.</summary>
    int? ClientId { get; }
}