using AgenceVoyage.Server.Data.Entities;
using AgenceVoyage.Server.Security;
using AgenceVoyage.Shared;
using Microsoft.EntityFrameworkCore;

namespace AgenceVoyage.Server.Data;

// Crée la base et des comptes de démonstration au premier lancement (si Seed:Enabled = true).
public static class SeedData
{
    public const string DemoPassword = "Agence!2026";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher>();

        await db.Database.MigrateAsync();

        if (await db.Utilisateurs.AnyAsync())
        {
            return;
        }

        var hash = hasher.Hash(DemoPassword);

        db.Utilisateurs.AddRange(
            new Employe
            {
                Prenom = "Mireille", Nom = "Ngo", Email = "admin@horizon.cm", Telephone = "+237600000001",
                Role = RoleUtilisateur.Administrateur, Matricule = "ADM-001", MotDePasseHache = hash, TelephoneVerifie = true
            },
            new Employe
            {
                Prenom = "Joseph", Nom = "Tchinda", Email = "comptable@horizon.cm", Telephone = "+237600000002",
                Role = RoleUtilisateur.Comptable, Matricule = "CPT-001", MotDePasseHache = hash, TelephoneVerifie = true
            },
            new Employe
            {
                Prenom = "Alain", Nom = "Mbarga", Email = "controleur@horizon.cm", Telephone = "+237600000003",
                Role = RoleUtilisateur.Controleur, Matricule = "CTL-001", MotDePasseHache = hash, TelephoneVerifie = true
            },
            new Employe
            {
                Prenom = "Sandrine", Nom = "Fotso", Email = "support@horizon.cm", Telephone = "+237600000004",
                Role = RoleUtilisateur.Support, Matricule = "SUP-001", MotDePasseHache = hash, TelephoneVerifie = true
            },
            new Chauffeur
            {
                Prenom = "Pierre", Nom = "Essomba", Email = "chauffeur@horizon.cm", Telephone = "+237600000005",
                Role = RoleUtilisateur.Chauffeur, Matricule = "CHF-001", NumPermis = "CM-123456",
                MotDePasseHache = hash, TelephoneVerifie = true
            },
            new Client
            {
                Prenom = "Aïcha", Nom = "Bello", Email = "client@horizon.cm", Telephone = "+237600000006",
                Role = RoleUtilisateur.Client, PieceIdentite = "CNI-000000", MotDePasseHache = hash, TelephoneVerifie = true
            });

        await db.SaveChangesAsync();
    }
}
