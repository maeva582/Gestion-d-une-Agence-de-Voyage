using AgenceVoyage.Server.Data;
using AgenceVoyage.Server.Data.Entities;
using AgenceVoyage.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace AgenceVoyage.Server.Services;

// Journal des actions : qui a fait quoi, et quand.
public sealed class AuditService(AppDbContext db, TimeProvider clock)
{
    public async Task LogAsync(
        Guid? userId,
        string action,
        string entity,
        string? entityId = null,
        string? details = null,
        CancellationToken ct = default)
    {
        db.AuditLogs.Add(new AuditLog
        {
            UtilisateurId = userId,
            Action = action,
            Entite = entity,
            EntiteId = entityId,
            Details = details,
            DateHeure = clock.GetUtcNow().UtcDateTime
        });

        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AuditEntryDto>> ListAsync(string? search, int take, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 500);
        var query = db.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(a =>
                a.Action.ToLower().Contains(term) ||
                a.Entite.ToLower().Contains(term) ||
                (a.Details != null && a.Details.ToLower().Contains(term)) ||
                (a.Utilisateur != null && (
                    a.Utilisateur.Nom.ToLower().Contains(term) ||
                    a.Utilisateur.Prenom.ToLower().Contains(term) ||
                    a.Utilisateur.Email.Contains(term))));
        }

        var rows = await query
            .OrderByDescending(a => a.DateHeure)
            .Take(take)
            .Select(a => new AuditEntryDto(
                a.Id,
                a.DateHeure,
                a.Utilisateur != null ? a.Utilisateur.Prenom + " " + a.Utilisateur.Nom : "Système",
                a.Action,
                a.Entite,
                a.EntiteId,
                a.Details))
            .ToListAsync(ct);

        // Les dates sont enregistrées en UTC : on le précise pour que le client les convertisse en heure locale.
        return rows.Select(r => r with { DateHeure = DateTime.SpecifyKind(r.DateHeure, DateTimeKind.Utc) }).ToList();
    }
}
