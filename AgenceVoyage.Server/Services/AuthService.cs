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

public sealed partial class AuthService(AppDbContext db, PasswordHasher hasher, TokenService tokens, AuditService audit)
{
    // Inscription : toute personne qui s'inscrit devient un Client.
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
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

        if (!TelephoneRegex().IsMatch(telephone))
        {
            throw new ValidationAppException("Numéro de téléphone invalide (8 à 15 chiffres, « + » autorisé au début).");
        }

        ValidatePassword(request.Password);

        if (await db.Utilisateurs.AnyAsync(u => u.Email == email, ct))
        {
            throw new ConflictAppException("Cette adresse e-mail est déjà utilisée.");
        }

        var client = new Client
        {
            Nom = nom,
            Prenom = prenom,
            Email = email,
            Telephone = telephone,
            PieceIdentite = string.IsNullOrWhiteSpace(request.PieceIdentite) ? null : request.PieceIdentite.Trim(),
            MotDePasseHache = hasher.Hash(request.Password),
            Role = RoleUtilisateur.Client
        };

        db.Clients.Add(client);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(client.Id, "Inscription", "Compte", client.Id.ToString(), null, ct);
        return await tokens.IssueAsync(client, ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (email.Length == 0 || string.IsNullOrEmpty(request.Password))
        {
            throw new ValidationAppException("E-mail et mot de passe requis.");
        }

        var user = await db.Utilisateurs.FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null)
        {
            // Même durée de calcul que pour un vrai compte : on ne révèle pas si l'e-mail existe.
            hasher.Verify(request.Password, PasswordHasher.DummyHash);
            var shown = email.Length > 100 ? email[..100] : email;
            await audit.LogAsync(null, "Échec de connexion", "Compte", null, $"E-mail inconnu : {shown}", ct);
            throw new UnauthorizedAppException("E-mail ou mot de passe incorrect.");
        }

        if (!hasher.Verify(request.Password, user.MotDePasseHache))
        {
            await audit.LogAsync(user.Id, "Échec de connexion", "Compte", user.Id.ToString(), "Mot de passe incorrect", ct);
            throw new UnauthorizedAppException("E-mail ou mot de passe incorrect.");
        }

        if (!user.Actif)
        {
            await audit.LogAsync(user.Id, "Connexion refusée", "Compte", user.Id.ToString(), "Compte désactivé", ct);
            throw new ForbiddenAppException("Ce compte est désactivé.");
        }

        await audit.LogAsync(user.Id, "Connexion", "Compte", user.Id.ToString(), null, ct);
        return await tokens.IssueAsync(user, ct);
    }

    public async Task<UserDto> GetProfileAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Utilisateurs.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundAppException("Utilisateur introuvable.");
        return user.ToDto();
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await db.Utilisateurs.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundAppException("Utilisateur introuvable.");

        if (!hasher.Verify(request.CurrentPassword, user.MotDePasseHache))
        {
            throw new ValidationAppException("Mot de passe actuel incorrect.");
        }

        ValidatePassword(request.NewPassword);
        user.MotDePasseHache = hasher.Hash(request.NewPassword);
        await db.SaveChangesAsync(ct);
        await tokens.RevokeAllAsync(userId, ct);
        await audit.LogAsync(userId, "Changement de mot de passe", "Compte", userId.ToString(), null, ct);
    }

    // Règle : 8 caractères minimum et au moins 3 types parmi minuscules, majuscules, chiffres, symboles.
    public static void ValidatePassword(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            throw new ValidationAppException("Le mot de passe doit contenir au moins 8 caractères.");
        }

        var classes = 0;
        if (password.Any(char.IsLower)) classes++;
        if (password.Any(char.IsUpper)) classes++;
        if (password.Any(char.IsDigit)) classes++;
        if (password.Any(c => !char.IsLetterOrDigit(c))) classes++;

        if (classes < 3)
        {
            throw new ValidationAppException(
                "Le mot de passe doit mélanger au moins 3 types de caractères (minuscules, majuscules, chiffres, symboles).");
        }
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var address = new MailAddress(email);
            return address.Address == email;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    [GeneratedRegex(@"^\+?[0-9]{8,15}$")]
    private static partial Regex TelephoneRegex();
}
