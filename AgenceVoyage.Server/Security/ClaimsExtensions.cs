using System.Security.Claims;
using AgenceVoyage.Server.Infrastructure;

namespace AgenceVoyage.Server.Security;

public static class ClaimsExtensions
{
    // Identifiant de l'utilisateur connecté, lu dans son jeton.
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? user.FindFirst("sub")?.Value;
        return Guid.TryParse(value, out var id)
            ? id
            : throw new UnauthorizedAppException("Session invalide.");
    }
}
