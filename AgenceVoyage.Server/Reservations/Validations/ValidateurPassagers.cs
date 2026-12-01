using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Enums;
using AgenceVoyage.Shared.Reservations.Regles;

namespace AgenceVoyage.Server.Reservations.Validations;

/// <summary>
/// Vérifie les règles de la liste des passagers d'une réservation.
/// </summary>
public class ValidateurPassagers
{
    public ResultatValidationDto Valider(IReadOnlyList<PassagerDto>? passagers)
    {
        var resultat = new ResultatValidationDto();

        if (passagers is null || passagers.Count == 0)
        {
            resultat.Erreurs.Add("Il faut au moins un passager.");
            return resultat;
        }

        // 1. Champs obligatoires et âge valide, passager par passager
        bool tousLesAgesSontValides = true;

        for (int i = 0; i < passagers.Count; i++)
        {
            var passager = passagers[i];
            int numero = i + 1;

            if (string.IsNullOrWhiteSpace(passager.Nom))
                resultat.Erreurs.Add($"Passager {numero} : le nom est obligatoire.");

            if (string.IsNullOrWhiteSpace(passager.Prenom))
                resultat.Erreurs.Add($"Passager {numero} : le prénom est obligatoire.");

            if (!RegleCategorie.EstAgeValide(passager.Age))
            {
                resultat.Erreurs.Add($"Passager {numero} : l'âge doit être entre 0 et {RegleCategorie.AgeMaximum}.");
                tousLesAgesSontValides = false;
            }
        }

        // Sans âges valides, on ne peut pas calculer les catégories : on s'arrête ici
        if (!tousLesAgesSontValides)
            return resultat;

        // 2. Règles qui lient les passagers entre eux
        int nbAdultes = passagers.Count(p => p.Categorie == CategoriePassager.Adulte);
        int nbBebes = passagers.Count(p => p.Categorie == CategoriePassager.Bebe);

        if (nbAdultes == 0)
        {
            resultat.Erreurs.Add("Au moins un adulte doit voyager : les enfants de moins de 12 ans et les bébés ne peuvent pas voyager seuls.");
        }
        else if (nbBebes > nbAdultes)
        {
            resultat.Erreurs.Add($"Il y a {nbBebes} bébé(s) pour {nbAdultes} adulte(s) : un adulte ne peut emmener qu'un seul bébé.");
        }

        return resultat;
    }

    /// <summary>Nombre de sièges à réserver : tous les passagers sauf les bébés.</summary>
    public int NombreSiegesRequis(IEnumerable<PassagerDto> passagers) =>
        passagers.Count(p => RegleCategorie.NecessiteSiege(p.Categorie));
}