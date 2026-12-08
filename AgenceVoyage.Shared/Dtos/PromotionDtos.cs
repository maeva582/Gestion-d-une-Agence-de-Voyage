namespace AgenceVoyage.Shared.Dtos;

// Promotions (codes de réduction) et fidélité.

public sealed record PromotionDto(
    Guid Id,
    string Code,
    int Pourcentage,
    DateTime? DateDebut,
    DateTime DateFin,
    bool Actif,
    bool EstValide);

public sealed record SavePromotionRequest(
    string Code,
    int Pourcentage,
    DateTime? DateDebut,
    DateTime DateFin,
    bool Actif);

// Réponse à « ce code promo est-il utilisable ? ».
public sealed record PromoCheckResult(bool Valide, string Message, int Pourcentage, Guid? PromotionId);

public sealed record LoyaltyDto(int Points);
