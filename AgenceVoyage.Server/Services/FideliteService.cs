using AgenceVoyage.Server.Data;
using AgenceVoyage.Server.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AgenceVoyage.Server.Services;

// Points de fidélité : 1 point gagné pour chaque tranche de 1 000 FCFA payée.
// Le module Paiement appelle AddPointsAsync quand un paiement est confirmé.
public sealed class FideliteService(AppDbContext db, AuditService audit)
{
    public const int FcfaParPoint = 1000;

    public static int PointsFor(int amountFcfa) => Math.Max(0, amountFcfa) / FcfaParPoint;

    public async Task<int> GetPointsAsync(Guid clientId, CancellationToken ct = default)
    {
        var client = await db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clientId, ct)
            ?? throw new NotFoundAppException("Client introuvable.");
        return client.PointsFidelite;
    }

    public async Task<int> AddPointsAsync(Guid clientId, int amountFcfa, CancellationToken ct = default)
    {
        var client = await db.Clients.FirstOrDefaultAsync(c => c.Id == clientId, ct)
            ?? throw new NotFoundAppException("Client introuvable.");

        var points = PointsFor(amountFcfa);
        if (points == 0)
        {
            return client.PointsFidelite;
        }

        client.PointsFidelite += points;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(clientId, "Points de fidélité ajoutés", "Client", clientId.ToString(), $"+{points} point(s)", ct);
        return client.PointsFidelite;
    }
}
