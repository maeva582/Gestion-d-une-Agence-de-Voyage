using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Server.Reservations.Services;

/// <summary>
/// Calcule le prix d'une réservation : tarif par catégorie de passager,
/// suppléments de bagages, remise de groupe ou code promo.
/// Tous les montants sont en FCFA (nombres entiers).
/// </summary>
public class CalculateurPrix
{
    public const int PoidsSouteInclusKg = 20;
    public const int SupplementParKgFcfa = 1000;
    public const int PourcentageTarifEnfant = 50;
    public const int SeuilGroupe = 10;
    public const int PourcentageRemiseGroupe = 10;

    public ResultatPrixDto Calculer(DemandePrixDto demande)
    {
        ArgumentNullException.ThrowIfNull(demande);

        if (demande.TarifAdulteFcfa < 0)
            throw new ArgumentException("Le tarif adulte ne peut pas être négatif.", nameof(demande));
        if (demande.Passagers.Count == 0)
            throw new ArgumentException("Il faut au moins un passager.", nameof(demande));
        if (demande.PourcentagePromo is < 0 or > 100)
            throw new ArgumentException("Le pourcentage du code promo doit être entre 0 et 100.", nameof(demande));

        var resultat = new ResultatPrixDto();

        // 1. Une ligne de prix par passager
        foreach (var passager in demande.Passagers)
        {
            if (passager.PoidsSouteKg < 0)
                throw new ArgumentException("Le poids d'un bagage ne peut pas être négatif.", nameof(demande));

            int kgSupplementaires = CalculerKgSupplementaires(passager.PoidsSouteKg);

            var ligne = new LignePrixDto
            {
                Categorie = passager.Categorie,
                TarifFcfa = CalculerTarif(passager.Categorie, demande.TarifAdulteFcfa),
                KgSupplementaires = kgSupplementaires,
                SupplementBagagesFcfa = kgSupplementaires * SupplementParKgFcfa
            };

            resultat.Lignes.Add(ligne);
            resultat.SousTotalBilletsFcfa += ligne.TarifFcfa;
            resultat.TotalSupplementsFcfa += ligne.SupplementBagagesFcfa;
        }

        // 2. Remise : groupe ou code promo, on garde la plus avantageuse
        int nbPassagersPayants = demande.Passagers.Count(p => p.Categorie != CategoriePassager.Bebe);
        int pourcentageGroupe = nbPassagersPayants >= SeuilGroupe ? PourcentageRemiseGroupe : 0;
        int pourcentagePromo = demande.PourcentagePromo;

        if (pourcentageGroupe == 0 && pourcentagePromo == 0)
        {
            resultat.TypeRemise = TypeRemise.Aucune;
            resultat.PourcentageRemise = 0;
        }
        else if (pourcentagePromo > pourcentageGroupe)
        {
            resultat.TypeRemise = TypeRemise.CodePromo;
            resultat.PourcentageRemise = pourcentagePromo;
        }
        else
        {
            resultat.TypeRemise = TypeRemise.Groupe;
            resultat.PourcentageRemise = pourcentageGroupe;
        }

        resultat.MontantRemiseFcfa = Arrondir(resultat.SousTotalBilletsFcfa * resultat.PourcentageRemise / 100m);

        // 3. Total : billets - remise + suppléments de bagages
        resultat.TotalFcfa = resultat.SousTotalBilletsFcfa
                             - resultat.MontantRemiseFcfa
                             + resultat.TotalSupplementsFcfa;

        return resultat;
    }

    private static int CalculerTarif(CategoriePassager categorie, int tarifAdulte) => categorie switch
    {
        CategoriePassager.Adulte => tarifAdulte,
        CategoriePassager.Enfant => Arrondir(tarifAdulte * PourcentageTarifEnfant / 100m),
        CategoriePassager.Bebe => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(categorie))
    };

    private static int CalculerKgSupplementaires(decimal poidsSouteKg)
    {
        if (poidsSouteKg <= PoidsSouteInclusKg)
            return 0;

        // Arrondi au kilo supérieur : 20,5 kg => 1 kg de supplément
        return (int)Math.Ceiling(poidsSouteKg - PoidsSouteInclusKg);
    }

    private static int Arrondir(decimal montant) =>
        (int)Math.Round(montant, MidpointRounding.AwayFromZero);
}
