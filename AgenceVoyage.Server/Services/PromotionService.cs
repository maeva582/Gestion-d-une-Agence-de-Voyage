using System.Text.RegularExpressions;
using AgenceVoyage.Server.Data;
using AgenceVoyage.Server.Data.Entities;
using AgenceVoyage.Server.Infrastructure;
using AgenceVoyage.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace AgenceVoyage.Server.Services;

// Promotions : gestion par l'administrateur, et vérification d'un code par le module de réservation.
public sealed class PromotionService(AppDbContext db, AuditService audit, TimeProvider clock)
{
    // ===== Utilisé par le module Réservation =====

    // Vérifie un code saisi par le client.
    public async Task<PromoCheckResult> CheckCodeAsync(string? code, CancellationToken ct = default)
    {
        var normalized = Normalize(code);
        if (normalized.Length == 0)
        {
            return new PromoCheckResult(false, "Saisissez un code promo.", 0, null);
        }

        var promo = await db.Promotions.AsNoTracking().FirstOrDefaultAsync(p => p.Code == normalized, ct);
        if (promo is null)
        {
            return new PromoCheckResult(false, "Code promo inconnu.", 0, null);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        if (!promo.Actif)
        {
            return new PromoCheckResult(false, "Ce code n'est plus actif.", 0, null);
        }

        if (promo.DateDebut is { } start && start > now)
        {
            return new PromoCheckResult(false, "Ce code n'est pas encore valable.", 0, null);
        }

        if (promo.DateFin < now)
        {
            return new PromoCheckResult(false, "Ce code a expiré.", 0, null);
        }

        return new PromoCheckResult(true, $"Réduction de {promo.Pourcentage} % appliquée.", promo.Pourcentage, promo.Id);
    }

    // Prix après réduction (montants en FCFA, arrondi à l'entier le plus proche).
    public static int ApplyDiscount(int amount, int percent)
    {
        percent = Math.Clamp(percent, 0, 100);
        return amount - (int)Math.Round(amount * percent / 100.0, MidpointRounding.AwayFromZero);
    }

    // ===== Utilisé par l'écran de l'administrateur =====

    public async Task<IReadOnlyList<PromotionDto>> ListAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var items = await db.Promotions.AsNoTracking().OrderByDescending(p => p.DateFin).ToListAsync(ct);
        return items.Select(p => ToDto(p, now)).ToList();
    }

    public async Task<PromotionDto> CreateAsync(Guid actingUserId, SavePromotionRequest request, CancellationToken ct = default)
    {
        var code = ValidateAndNormalize(request);
        if (await db.Promotions.AnyAsync(p => p.Code == code, ct))
        {
            throw new ConflictAppException("Ce code existe déjà.");
        }

        var promo = new Promotion
        {
            Code = code,
            Pourcentage = request.Pourcentage,
            DateDebut = request.DateDebut?.Date,
            DateFin = EndOfDay(request.DateFin),
            Actif = request.Actif
        };

        db.Promotions.Add(promo);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(actingUserId, "Création d'une promotion", "Promotion", promo.Id.ToString(),
            $"{promo.Code} : {promo.Pourcentage} %", ct);
        return ToDto(promo, clock.GetUtcNow().UtcDateTime);
    }

    public async Task<PromotionDto> UpdateAsync(Guid actingUserId, Guid id, SavePromotionRequest request, CancellationToken ct = default)
    {
        var promo = await db.Promotions.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundAppException("Promotion introuvable.");

        var code = ValidateAndNormalize(request);
        if (await db.Promotions.AnyAsync(p => p.Code == code && p.Id != id, ct))
        {
            throw new ConflictAppException("Ce code existe déjà.");
        }

        promo.Code = code;
        promo.Pourcentage = request.Pourcentage;
        promo.DateDebut = request.DateDebut?.Date;
        promo.DateFin = EndOfDay(request.DateFin);
        promo.Actif = request.Actif;

        await db.SaveChangesAsync(ct);
        await audit.LogAsync(actingUserId, "Modification d'une promotion", "Promotion", promo.Id.ToString(),
            $"{promo.Code} : {promo.Pourcentage} %, {(promo.Actif ? "active" : "inactive")}", ct);
        return ToDto(promo, clock.GetUtcNow().UtcDateTime);
    }

    public async Task DeleteAsync(Guid actingUserId, Guid id, CancellationToken ct = default)
    {
        var promo = await db.Promotions.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundAppException("Promotion introuvable.");

        if (await db.Reservations.AnyAsync(r => r.PromotionId == id, ct))
        {
            throw new ConflictAppException("Cette promotion a déjà été utilisée : désactivez-la plutôt que de la supprimer.");
        }

        db.Promotions.Remove(promo);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(actingUserId, "Suppression d'une promotion", "Promotion", id.ToString(), promo.Code, ct);
    }

    // ===== Outils internes =====

    private static string Normalize(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    private static string ValidateAndNormalize(SavePromotionRequest request)
    {
        var code = Normalize(request.Code);
        if (!Regex.IsMatch(code, "^[A-Z0-9-]{3,20}$"))
        {
            throw new ValidationAppException("Le code doit contenir 3 à 20 lettres, chiffres ou tirets.");
        }

        if (request.Pourcentage is < 1 or > 100)
        {
            throw new ValidationAppException("La réduction doit être comprise entre 1 et 100 %.");
        }

        if (request.DateDebut is { } start && start.Date > request.DateFin.Date)
        {
            throw new ValidationAppException("La date de fin doit être après la date de début.");
        }

        return code;
    }

    // La promotion reste valable toute la journée de sa date de fin.
    private static DateTime EndOfDay(DateTime date) => date.Date.AddDays(1).AddTicks(-1);

    private static PromotionDto ToDto(Promotion p, DateTime now) =>
        new(p.Id, p.Code, p.Pourcentage, p.DateDebut, p.DateFin, p.Actif,
            p.Actif && (p.DateDebut is null || p.DateDebut <= now) && p.DateFin >= now);
}
