using System.Net.Mail;
using System.Text.RegularExpressions;
using AgenceVoyage.Server.Data;
using AgenceVoyage.Server.Data.Entities;
using AgenceVoyage.Server.Infrastructure;
using AgenceVoyage.Server.Security;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace AgenceVoyage.Server.Services;

// Gestion des comptes (réservée à l'administrateur) : lister, créer un employé, changer un rôle, activer ou désactiver.
public sealed class AccountService(AppDbContext db, PasswordHasher hasher, TokenService tokens, AuditService audit)
{
    public async Task<IReadOnlyList<AccountDto>> ListAsync(string? search, RoleUtilisateur? role, CancellationToken ct = default)
    {
        var query = db.Utilisateurs.AsNoTracking().AsQueryable();

        if (role is not null)
        {
            var wanted = role.Value;
            query = query.Where(u => u.Role == wanted);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u =>
                u.Nom.ToLower().Contains(term) ||
                u.Prenom.ToLower().Contains(term) ||
                u.Email.Contains(term));
        }

        return await query
            .OrderBy(u => u.Nom)
            .ThenBy(u => u.Prenom)
            .Select(u => new AccountDto(u.Id, u.Nom, u.Prenom, u.Email, u.Telephone, u.Role, u.Actif, u.CreeLe))
            .ToListAsync(ct);
    }

    public async Task<AccountDto> CreateEmployeeAsync(Guid actingUserId, CreateEmployeeRequest request, CancellationToken ct = default)
    {
        if (request.Role == RoleUtilisateur.Client)
        {
            throw new ValidationAppException("Un client s'inscrit lui-même : choisissez un rôle d'employé.");
        }

        var nom = (request.Nom ?? string.Empty).Trim();
        var prenom = (request.Prenom ?? string.Empty).Trim();
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var telephone = (request.Telephone ?? string.Empty).Trim();

        if (nom.Length is 0 or > 64 || prenom.Length is 0 or > 64)
        {
            throw new ValidationAppException("Le nom et le prénom sont obligatoires (64 caractères maximum).");
        }

        if (!IsValidEmail(email))
        {
            throw new ValidationAppException("Adresse e-mail invalide.");
        }

        if (!Regex.IsMatch(telephone, @"^\+?[0-9]{8,15}$"))
        {
            throw new ValidationAppException("Numéro de téléphone invalide (8 à 15 chiffres, « + » autorisé au début).");
        }

        AuthService.ValidatePassword(request.Password);

        if (await db.Utilisateurs.AnyAsync(u => u.Email == email, ct))
        {
            throw new ConflictAppException("Cette adresse e-mail est déjà utilisée.");
        }

        Employe employe;
        if (request.Role == RoleUtilisateur.Chauffeur)
        {
            var permis = (request.NumPermis ?? string.Empty).Trim();
            if (permis.Length == 0)
            {
                throw new ValidationAppException("Le numéro de permis est obligatoire pour un chauffeur.");
            }

            employe = new Chauffeur { NumPermis = permis };
        }
        else
        {
            employe = new Employe();
        }

        employe.Nom = nom;
        employe.Prenom = prenom;
        employe.Email = email;
        employe.Telephone = telephone;
        employe.Role = request.Role;
        employe.Matricule = await NextMatriculeAsync(request.Role, ct);
        employe.MotDePasseHache = hasher.Hash(request.Password);
        employe.TelephoneVerifie = true;

        db.Employes.Add(employe);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(actingUserId, "Création d'un employé", "Compte", employe.Id.ToString(),
            $"{employe.Role} : {employe.Prenom} {employe.Nom}", ct);
        return ToAccount(employe);
    }

    // Le rôle ne change qu'entre contrôleur, support, comptable et administrateur
    // (un client ou un chauffeur est un autre type de compte).
    public async Task<AccountDto> ChangeRoleAsync(Guid actingUserId, Guid id, RoleUtilisateur newRole, CancellationToken ct = default)
    {
        var user = await db.Utilisateurs.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundAppException("Compte introuvable.");

        if (user is not Employe || user is Chauffeur || newRole is RoleUtilisateur.Client or RoleUtilisateur.Chauffeur)
        {
            throw new ValidationAppException("Le rôle ne peut changer qu'entre contrôleur, support, comptable et administrateur.");
        }

        if (id == actingUserId)
        {
            throw new ValidationAppException("Vous ne pouvez pas changer votre propre rôle.");
        }

        if (user.Role == RoleUtilisateur.Administrateur && newRole != RoleUtilisateur.Administrateur
            && !await AnotherActiveAdminExistsAsync(id, ct))
        {
            throw new ValidationAppException("Il doit rester au moins un administrateur actif.");
        }

        var oldRole = user.Role;
        user.Role = newRole;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(actingUserId, "Changement de rôle", "Compte", id.ToString(),
            $"{user.Prenom} {user.Nom} : {oldRole} → {newRole}", ct);

        // Le rôle est écrit dans le jeton : on force une nouvelle connexion pour qu'il soit pris en compte.
        await tokens.RevokeAllAsync(id, ct);
        return ToAccount(user);
    }

    public async Task<AccountDto> SetActiveAsync(Guid actingUserId, Guid id, bool actif, CancellationToken ct = default)
    {
        var user = await db.Utilisateurs.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundAppException("Compte introuvable.");

        if (!actif)
        {
            if (id == actingUserId)
            {
                throw new ValidationAppException("Vous ne pouvez pas désactiver votre propre compte.");
            }

            if (user.Role == RoleUtilisateur.Administrateur && !await AnotherActiveAdminExistsAsync(id, ct))
            {
                throw new ValidationAppException("Il doit rester au moins un administrateur actif.");
            }
        }

        user.Actif = actif;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(actingUserId, actif ? "Activation d'un compte" : "Désactivation d'un compte", "Compte",
            id.ToString(), $"{user.Prenom} {user.Nom}", ct);

        if (!actif)
        {
            await tokens.RevokeAllAsync(id, ct);
        }

        return ToAccount(user);
    }

    private Task<bool> AnotherActiveAdminExistsAsync(Guid excludedId, CancellationToken ct) =>
        db.Utilisateurs.AnyAsync(u => u.Role == RoleUtilisateur.Administrateur && u.Actif && u.Id != excludedId, ct);

    private async Task<string> NextMatriculeAsync(RoleUtilisateur role, CancellationToken ct)
    {
        var prefix = role switch
        {
            RoleUtilisateur.Administrateur => "ADM",
            RoleUtilisateur.Comptable => "CPT",
            RoleUtilisateur.Controleur => "CTL",
            RoleUtilisateur.Support => "SUP",
            _ => "CHF"
        };

        var count = await db.Employes.CountAsync(e => e.Role == role, ct);
        return $"{prefix}-{count + 1:000}";
    }

    private static AccountDto ToAccount(Utilisateur u) =>
        new(u.Id, u.Nom, u.Prenom, u.Email, u.Telephone, u.Role, u.Actif, u.CreeLe);

    private static bool IsValidEmail(string email)
    {
        try
        {
            return new MailAddress(email).Address == email;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
