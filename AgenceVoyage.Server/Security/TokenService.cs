using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AgenceVoyage.Server.Data;
using AgenceVoyage.Server.Data.Entities;
using AgenceVoyage.Server.Infrastructure;
using AgenceVoyage.Server.Services;
using AgenceVoyage.Shared.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AgenceVoyage.Server.Security;

// Fabrique et contrôle les jetons : jeton d'accès (JWT, court) et jeton de renouvellement (long).
public sealed class TokenService(IOptions<JwtOptions> options, AppDbContext db, TimeProvider clock)
{
    private readonly JwtOptions _options = options.Value;

    public (string Token, DateTime ExpiresAtUtc) CreateAccessToken(Utilisateur user)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(_options.AccessTokenMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, $"{user.Prenom} {user.Nom}"),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
            ]),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        var handler = new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false };
        return (handler.CreateToken(descriptor), expires);
    }

    // Connexion réussie : on donne les deux jetons au client.
    public async Task<AuthResponse> IssueAsync(Utilisateur user, CancellationToken ct = default)
    {
        var (accessToken, expiresAt) = CreateAccessToken(user);
        var refresh = await CreateRefreshTokenAsync(user, ct);
        return new AuthResponse(accessToken, refresh, expiresAt, user.ToDto());
    }

    public async Task<string> CreateRefreshTokenAsync(Utilisateur user, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        db.RefreshTokens.Add(new RefreshToken
        {
            UtilisateurId = user.Id,
            TokenHash = Hash(token),
            CreeLe = now,
            ExpireLe = now.AddDays(_options.RefreshTokenDays)
        });
        await db.SaveChangesAsync(ct);
        return token;
    }

    // Le jeton d'accès a expiré : on en redonne un nouveau (et un nouveau jeton de renouvellement).
    public async Task<AuthResponse> RefreshAsync(string token, CancellationToken ct = default)
    {
        var hash = Hash(token);
        var now = clock.GetUtcNow().UtcDateTime;
        var stored = await db.RefreshTokens
            .Include(t => t.Utilisateur)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (stored is null || stored.RevoqueLe is not null || stored.ExpireLe <= now || !stored.Utilisateur.Actif)
        {
            throw new UnauthorizedAppException("Session expirée, veuillez vous reconnecter.");
        }

        // Un jeton de renouvellement ne sert qu'une fois.
        stored.RevoqueLe = now;
        await db.SaveChangesAsync(ct);
        return await IssueAsync(stored.Utilisateur, ct);
    }

    public async Task RevokeAsync(string token, CancellationToken ct = default)
    {
        var hash = Hash(token);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is null || stored.RevoqueLe is not null)
        {
            return;
        }

        stored.RevoqueLe = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
    }

    // Déconnecte l'utilisateur partout (par exemple après un changement de mot de passe).
    public async Task RevokeAllAsync(Guid userId, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var tokens = await db.RefreshTokens
            .Where(t => t.UtilisateurId == userId && t.RevoqueLe == null && t.ExpireLe > now)
            .ToListAsync(ct);

        foreach (var token in tokens)
        {
            token.RevoqueLe = now;
        }

        await db.SaveChangesAsync(ct);
    }

    // On ne garde en base que l'empreinte du jeton, jamais le jeton lui-même.
    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
