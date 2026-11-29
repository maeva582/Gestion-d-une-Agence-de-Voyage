using AgenceVoyage.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgenceVoyage.Server.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Utilisateurs (module A)
    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Employe> Employes => Set<Employe>();
    public DbSet<Chauffeur> Chauffeurs => Set<Chauffeur>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<PassagerEnregistre> PassagersEnregistres => Set<PassagerEnregistre>();

    // Exploitation (module B)
    public DbSet<Ligne> Lignes => Set<Ligne>();
    public DbSet<Arret> Arrets => Set<Arret>();
    public DbSet<Escale> Escales => Set<Escale>();
    public DbSet<Tarif> Tarifs => Set<Tarif>();
    public DbSet<Bus> Bus => Set<Bus>();
    public DbSet<Siege> Sieges => Set<Siege>();
    public DbSet<Depart> Departs => Set<Depart>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Panne> Pannes => Set<Panne>();
    public DbSet<Maintenance> Maintenances => Set<Maintenance>();

    // Réservation, paiement, billets (modules C et D)
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Passager> Passagers => Set<Passager>();
    public DbSet<Billet> Billets => Set<Billet>();
    public DbSet<Bagage> Bagages => Set<Bagage>();
    public DbSet<Paiement> Paiements => Set<Paiement>();
    public DbSet<Remboursement> Remboursements => Set<Remboursement>();
    public DbSet<ListeAttente> ListesAttente => Set<ListeAttente>();
    public DbSet<Avis> Avis => Set<Avis>();
    public DbSet<Reclamation> Reclamations => Set<Reclamation>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // Par défaut : aucune suppression en cascade (évite les suppressions accidentelles).
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;

        // Les "parties" d'un ensemble disparaissent avec lui.
        b.Entity<Escale>().HasOne(e => e.Ligne).WithMany(l => l.Escales)
            .HasForeignKey(e => e.LigneId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Tarif>().HasOne(t => t.Ligne).WithMany(l => l.Tarifs)
            .HasForeignKey(t => t.LigneId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Siege>().HasOne(s => s.Bus).WithMany(x => x.Sieges)
            .HasForeignKey(s => s.BusId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Passager>().HasOne(p => p.Reservation).WithMany(r => r.Passagers)
            .HasForeignKey(p => p.ReservationId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Billet>().HasOne(x => x.Passager).WithOne(p => p.Billet)
            .HasForeignKey<Billet>(x => x.PassagerId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Bagage>().HasOne(x => x.Passager).WithMany(p => p.Bagages)
            .HasForeignKey(x => x.PassagerId).OnDelete(DeleteBehavior.Cascade);

        // Valeurs uniques.
        b.Entity<Utilisateur>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Promotion>().HasIndex(p => p.Code).IsUnique();
        b.Entity<Bus>().HasIndex(x => x.Immatriculation).IsUnique();
        b.Entity<Escale>().HasIndex(e => new { e.LigneId, e.Ordre }).IsUnique();
        b.Entity<Siege>().HasIndex(s => new { s.BusId, s.Numero }).IsUnique();
        b.Entity<Reservation>().HasIndex(r => r.Reference).IsUnique();
        b.Entity<Billet>().HasIndex(x => x.Numero).IsUnique();
        b.Entity<Avis>().HasIndex(a => a.ReservationId).IsUnique();

        // Une place ne peut être vendue qu'une fois par départ (les bébés sans siège sont ignorés).
        b.Entity<Passager>().HasIndex(p => new { p.DepartId, p.SiegeId }).IsUnique();

        b.Entity<RefreshToken>().HasIndex(t => t.TokenHash);
    }
}
