namespace AgenceVoyage.Shared.Reservations.Enums;

/// <summary>
/// Catégorie d'un passager, déterminée par son âge.
/// Bébé : moins de 2 ans, gratuit, sans siège.
/// Enfant : de 2 à 11 ans, demi-tarif, avec siège.
/// Adulte : à partir de 12 ans, plein tarif.
/// </summary>
public enum CategoriePassager
{
    Adulte = 0,
    Enfant = 1,
    Bebe = 2
}