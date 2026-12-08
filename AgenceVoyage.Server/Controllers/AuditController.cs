using AgenceVoyage.Server.Services;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgenceVoyage.Server.Controllers;

// Le journal est réservé à l'administrateur.
[ApiController]
[Route("api/audit")]
[Authorize(Roles = RoleNames.Administrateur)]
public class AuditController(AuditService audit) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AuditEntryDto>>> List(
        [FromQuery] string? search, [FromQuery] int take = 200, CancellationToken ct = default) =>
        Ok(await audit.ListAsync(search, take, ct));
}
