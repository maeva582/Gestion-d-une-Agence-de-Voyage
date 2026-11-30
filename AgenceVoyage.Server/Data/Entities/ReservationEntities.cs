using AgenceVoyage.Shared;

namespace AgenceVoyage.Server.Data.Entities;

// ===== Réservation, paiement, billets (modules C et D) =====

public class Reservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Reference { get; set; } = "";
    public Guid ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public Guid DepartId { get; set; }
    public Depart Depart { get; set; } = null!;

    // Arrêts de montée et de descente (ordres des escales de la ligne).
    public int OrdreDepart { get; set; }
    public int OrdreArrivee { get; set; }

    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
    public StatutReservation Statut { get; set; } = StatutReservation.EnAttente;
    public int MontantTotal { get; set; }

    // Fin du blocage des sièges (30 minutes) tant que le paiement n'est pas fait.
    public DateTime? ExpireLe { get; set; }

    public Guid? PromotionId { get; set; }
    public Promotion? Promotion { get; set; }

    public List<Passager> Passagers { get; set; } = [];
    public List<Paiement> Paiements { get; set; } = [];
}

public class Passager
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;

    // Copie de l'identifiant du départ : permet d'interdire qu'un siège soit vendu deux fois.
    // À l'annulation, remettre SiegeId à null pour libérer la place.
    public Guid DepartId { get; set; }
    public Depart Depart { get; set; } = null!;

    public string Nom { get; set; } = "";
    public int Age { get; set; }
    public CategoriePassager Categorie { get; set; }

    // Vide pour un bébé qui voyage sur les genoux d'un adulte.
    public Guid? SiegeId { get; set; }
    public Siege? Siege { get; set; }

    public Billet? Billet { get; set; }
    public List<Bagage> Bagages { get; set; } = [];
}

public class Billet
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PassagerId { get; set; }
    public Passager Passager { get; set; } = null!;
    public string Numero { get; set; } = "";
    public string CodeQr { get; set; } = "";
    public StatutBillet Statut { get; set; } = StatutBillet.Valide;

    // Contrôleur qui a validé le billet à la montée.
    public Guid? ValideParId { get; set; }
    public Employe? ValidePar { get; set; }
    public DateTime? ValideLe { get; set; }
}

public class Bagage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PassagerId { get; set; }
    public Passager Passager { get; set; } = null!;
    public TypeBagage Type { get; set; }
    public double PoidsDeclareKg { get; set; }
    public double? PoidsReelKg { get; set; }   // pesé par le contrôleur
    public int Supplement { get; set; }        // en FCFA
}

public class Paiement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public int Montant { get; set; }
    public ModePaiement Mode { get; set; }
    public StatutPaiement Statut { get; set; } = StatutPaiement.EnAttente;
    public string? ReferenceOperateur { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;

    public List<Remboursement> Remboursements { get; set; } = [];
}

public class Remboursement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PaiementId { get; set; }
    public Paiement Paiement { get; set; } = null!;
    public int Montant { get; set; }
    public string Motif { get; set; } = "";
    public StatutRemboursement Statut { get; set; } = StatutRemboursement.EnAttente;
    public DateTime Date { get; set; } = DateTime.UtcNow;

    // Obligatoire pour les gros montants : validé par l'administrateur.
    public Guid? ValideParId { get; set; }
    public Utilisateur? ValidePar { get; set; }
}

// Client en attente d'une place sur un départ complet.
public class ListeAttente
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public Guid DepartId { get; set; }
    public Depart Depart { get; set; } = null!;
    public DateTime DateInscription { get; set; } = DateTime.UtcNow;
    public bool Notifie { get; set; }
}

public class Avis
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public int Note { get; set; }   // de 1 à 5
    public string? Commentaire { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
}

public class Reclamation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public Guid? ReservationId { get; set; }
    public Reservation? Reservation { get; set; }
    public string Objet { get; set; } = "";
    public string Message { get; set; } = "";
    public StatutReclamation Statut { get; set; } = StatutReclamation.Ouverte;
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
    public string? Reponse { get; set; }
    public Guid? AgentId { get; set; }
    public Employe? Agent { get; set; }
}
