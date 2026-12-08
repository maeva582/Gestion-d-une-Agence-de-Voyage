using AgenceVoyage.Server.Security;
using AgenceVoyage.Server.Services;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgenceVoyage.Server.Controllers;

// Points de fidélité du client connecté.
[ApiController]
[Route("api/loyalty")]
[Authorize(Roles = RoleNames.Client)]
public class LoyaltyController(FideliteService loyalty) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<LoyaltyDto>> Me(CancellationToken ct) =>
        Ok(new LoyaltyDto(await loyalty.GetPointsAsync(User.GetUserId(), ct)));
}
