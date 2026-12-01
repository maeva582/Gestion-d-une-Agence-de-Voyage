using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Shared.Reservations.Regles;

/// <summary>
/// Règles qui déterminent la catégorie d'un passager à partir de son âge.
/// Utilisée par le client (affichage) et par le serveur (vérification).
/// </summary>
public static class RegleCategorie
{
    public const int AgeMinEnfant = 2;    // en dessous : bébé
    public const int AgeMinAdulte = 12;   // en dessous : enfant
    public const int AgeMaximum = 120;

    public static bool EstAgeValide(int age) => age >= 0 && age <= AgeMaximum;

    public static CategoriePassager DeterminerCategorie(int age)
    {
        if (!EstAgeValide(age))
            throw new ArgumentOutOfRangeException(nameof(age), $"L'âge doit être entre 0 et {AgeMaximum}.");

        if (age < AgeMinEnfant) return CategoriePassager.Bebe;
        if (age < AgeMinAdulte) return CategoriePassager.Enfant;
        return CategoriePassager.Adulte;
    }

    /// <summary>Un bébé voyage sur les genoux d'un adulte : il n'occupe pas de siège.</summary>
    public static bool NecessiteSiege(CategoriePassager categorie) =>
        categorie != CategoriePassager.Bebe;
}