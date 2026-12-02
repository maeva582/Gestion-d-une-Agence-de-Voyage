using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Reservations.Enums;
using AgenceVoyage.Shared.Reservations.Regles;

namespace AgenceVoyage.Shared.Reservations.Dtos;

/// <summary>Un passager saisi par le client.</summary>
public class PassagerDto
{
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public int Age { get; set; }

    /// <summary>
    /// Catégorie déduite de l'âge : elle n'est jamais saisie à la main.
    /// Attention : lève une exception si l'âge est invalide, d'où la vérification
    /// des âges dans le validateur avant tout calcul de catégorie.
    /// </summary>
    public CategoriePassager Categorie => RegleCategorie.DeterminerCategorie(Age);
}