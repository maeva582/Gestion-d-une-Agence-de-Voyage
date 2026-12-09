using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Shared.Reservations.Dtos;

/// <summary>Un passager tel que le client le saisit, avec ses bagages et son siège.</summary>
public class PassagerDemandeDto
{
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public int Age { get; set; }
    public bool BagageCabine { get; set; }
    public bool BagageSoute { get; set; }

    /// <summary>Poids du bagage en soute. Ignoré si BagageSoute est faux.</summary>
    public decimal PoidsSouteKg { get; set; }

    /// <summary>Siège choisi. Obligatoire sauf pour un bébé, qui voyage sur les genoux d'un adulte.</summary>
    public int? SiegeId { get; set; }
}

/// <summary>Données envoyées quand le client confirme sa réservation.</summary>
public class CreerReservationDto
{
    public int DepartId { get; set; }
    public string? CodePromo { get; set; }
    public List<PassagerDemandeDto> Passagers { get; set; } = new();
}

public class PassagerReservationDto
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

/// <summary>Une réservation, telle qu'elle est affichée au client.</summary>
public class ReservationDto
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public int DepartId { get; set; }
    public StatutReservation Statut { get; set; }
    public DateTime DateCreation { get; set; }

    /// <summary>Fin du délai de paiement (30 minutes après la création).</summary>
    public DateTime ExpireLe { get; set; }

    // Informations du départ, copiées au moment de la réservation
    public string NomLigne { get; set; } = string.Empty;
    public string VilleDepart { get; set; } = string.Empty;
    public string VilleArrivee { get; set; } = string.Empty;
    public DateTime DateHeureDepart { get; set; }
    public TypeBus TypeDeBus { get; set; }

    public string? CodePromo { get; set; }
    public TypeRemise TypeRemise { get; set; }
    public int PourcentageRemise { get; set; }
    public int MontantBilletsFcfa { get; set; }
    public int MontantRemiseFcfa { get; set; }
    public int MontantSupplementsFcfa { get; set; }
    public int MontantTotalFcfa { get; set; }

    // Renseignés après une annulation
    public DateTime? DateAnnulation { get; set; }
    public int PourcentageRemboursement { get; set; }
    public int MontantRemboursableFcfa { get; set; }

    public List<PassagerReservationDto> Passagers { get; set; } = new();
}

public class ResultatCreationReservationDto
{
    public List<string> Erreurs { get; set; } = new();
    public ReservationDto? Reservation { get; set; }

    public bool Succes => Erreurs.Count == 0 && Reservation is not null;
}

/// <summary>Résultat simple d'une opération : réussie ou non, avec un message.</summary>
public class ResultatOperationDto
{
    public bool Succes { get; set; }
    public string Message { get; set; } = string.Empty;
}
