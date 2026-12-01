using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Server.Reservations.Models;

/// <summary>Un passager d'une réservation, avec son siège, ses bagages et le prix calculé.</summary>
public class PassagerReservation
{
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public int Age { get; set; }
    public CategoriePassager Categorie { get; set; }
    public int? SiegeId { get; set; }
    public bool BagageCabine { get; set; }
    public bool BagageSoute { get; set; }
    public decimal PoidsSouteKg { get; set; }
    public int TarifFcfa { get; set; }
    public int KgSupplementaires { get; set; }
    public int SupplementBagagesFcfa { get; set; }
}

/// <summary>
/// Une réservation. Les montants et les informations du départ sont enregistrés au moment
/// de la création : si le tarif ou l'horaire change plus tard, cette réservation ne change pas.
/// </summary>
public class Reservation
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int DepartId { get; set; }
    public StatutReservation Statut { get; set; }
    public DateTime DateCreation { get; set; }
    public DateTime ExpireLe { get; set; }
    public DateTime? DateConfirmation { get; set; }
    public DateTime? DateAnnulation { get; set; }

    // Copie des informations du départ
    public string NomLigne { get; set; } = string.Empty;
    public string VilleDepart { get; set; } = string.Empty;
    public string VilleArrivee { get; set; } = string.Empty;
    public DateTime DateHeureDepart { get; set; }
    public TypeBus TypeDeBus { get; set; }

    public int TarifAdulteFcfa { get; set; }

    /// <summary>Code promo réellement appliqué (null s'il n'a pas servi).</summary>
    public string? CodePromo { get; set; }

    public TypeRemise TypeRemise { get; set; }
    public int PourcentageRemise { get; set; }
    public int MontantBilletsFcfa { get; set; }
    public int MontantRemiseFcfa { get; set; }
    public int MontantSupplementsFcfa { get; set; }
    public int MontantTotalFcfa { get; set; }

    // Renseignés après une annulation
    public int PourcentageRemboursement { get; set; }
    public int MontantRemboursableFcfa { get; set; }

    public List<PassagerReservation> Passagers { get; set; } = new();

    /// <summary>Les sièges de la réservation (les bébés n'en ont pas).</summary>
    public IEnumerable<int> SiegeIds =>
        Passagers.Where(p => p.SiegeId.HasValue).Select(p => p.SiegeId!.Value);
}
