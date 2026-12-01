using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Shared.Reservations.Dtos;

/// <summary>Un passager tel que le calcul du prix en a besoin.</summary>
public class PassagerPrixDto
{
    public CategoriePassager Categorie { get; set; }

    /// <summary>Poids du bagage en soute, en kg (0 s'il n'y en a pas).</summary>
    public decimal PoidsSouteKg { get; set; }
}

/// <summary>Données envoyées pour calculer le prix d'une réservation.</summary>
public class DemandePrixDto
{
    /// <summary>Tarif adulte du trajet pour le type de bus choisi (fourni par le module B).</summary>
    public int TarifAdulteFcfa { get; set; }

    public List<PassagerPrixDto> Passagers { get; set; } = new();

    /// <summary>Pourcentage du code promo (fourni par le module A). 0 s'il n'y en a pas.</summary>
    public int PourcentagePromo { get; set; }
}

/// <summary>Détail du prix pour un passager.</summary>
public class LignePrixDto
{
    public CategoriePassager Categorie { get; set; }
    public int TarifFcfa { get; set; }
    public int KgSupplementaires { get; set; }
    public int SupplementBagagesFcfa { get; set; }
}

/// <summary>Résultat complet du calcul, prêt à être affiché dans le récapitulatif.</summary>
public class ResultatPrixDto
{
    public List<LignePrixDto> Lignes { get; set; } = new();
    public int SousTotalBilletsFcfa { get; set; }
    public TypeRemise TypeRemise { get; set; }
    public int PourcentageRemise { get; set; }
    public int MontantRemiseFcfa { get; set; }
    public int TotalSupplementsFcfa { get; set; }
    public int TotalFcfa { get; set; }
}