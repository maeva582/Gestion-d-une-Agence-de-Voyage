using AgenceVoyage.Shared;

namespace AgenceVoyage.Server.Data.Entities;

// ===== Utilisateurs (module A) =====

// Classe de base : une seule table "Utilisateurs" contient clients et employés.
public abstract class Utilisateur
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public string Email { get; set; } = "";
    public string Telephone { get; set; } = "";
    public string MotDePasseHache { get; set; } = "";
    public RoleUtilisateur Role { get; set; }
    public bool Actif { get; set; } = true;
    public bool TelephoneVerifie { get; set; }
    public string Langue { get; set; } = "fr";
    public DateTime CreeLe { get; set; } = DateTime.UtcNow;

    public List<Notification> Notifications { get; set; } = [];
}

public class Client : Utilisateur
{
    public string? PieceIdentite { get; set; }
    public int PointsFidelite { get; set; }

    public List<Reservation> Reservations { get; set; } = [];
    public List<PassagerEnregistre> PassagersEnregistres { get; set; } = [];
}

// Contrôleur, agent de support, comptable, administrateur : on les distingue par Role.
public class Employe : Utilisateur
{
    public string Matricule { get; set; } = "";
}

public class Chauffeur : Employe
{
    public string NumPermis { get; set; } = "";
}

public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UtilisateurId { get; set; }
    public Utilisateur Utilisateur { get; set; } = null!;
    public TypeNotification Type { get; set; }
    public string Message { get; set; } = "";
    public DateTime DateEnvoi { get; set; } = DateTime.UtcNow;
    public bool Lue { get; set; }
}

// Jeton de renouvellement de session (on stocke seulement son hash).
public class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UtilisateurId { get; set; }
    public Utilisateur Utilisateur { get; set; } = null!;
    public string TokenHash { get; set; } = "";
    public DateTime CreeLe { get; set; } = DateTime.UtcNow;
    public DateTime ExpireLe { get; set; }
    public DateTime? RevoqueLe { get; set; }
}

// Journal des actions : qui a fait quoi et quand.
public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UtilisateurId { get; set; }
    public Utilisateur? Utilisateur { get; set; }
    public string Action { get; set; } = "";
    public string Entite { get; set; } = "";
    public string? EntiteId { get; set; }
    public string? Details { get; set; }
    public DateTime DateHeure { get; set; } = DateTime.UtcNow;
}

public class Promotion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public int Pourcentage { get; set; }
    public DateTime? DateDebut { get; set; }
    public DateTime DateFin { get; set; }
    public bool Actif { get; set; } = true;
}

// Passagers fréquents d'un client (proches, enfants...) pour réserver plus vite.
public class PassagerEnregistre
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public string Nom { get; set; } = "";
    public int Age { get; set; }
    public string? PieceIdentite { get; set; }
}
