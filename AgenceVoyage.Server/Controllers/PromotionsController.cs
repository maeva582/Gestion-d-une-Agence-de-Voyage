using AgenceVoyage.Server.Security;
using AgenceVoyage.Server.Services;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgenceVoyage.Server.Controllers;

[ApiController]
[Route("api/promotions")]
public class PromotionsController(PromotionService promotions) : ControllerBase
{
    // Gestion : réservée à l'administrateur.

    [Authorize(Roles = RoleNames.Administrateur)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PromotionDto>>> List(CancellationToken ct) =>
        Ok(await promotions.ListAsync(ct));

    [Authorize(Roles = RoleNames.Administrateur)]
    [HttpPost]
    public async Task<ActionResult<PromotionDto>> Create([FromBody] SavePromotionRequest request, CancellationToken ct) =>
        Ok(await promotions.CreateAsync(User.GetUserId(), request, ct));

    [Authorize(Roles = RoleNames.Administrateur)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<PromotionDto>> Update(Guid id, [FromBody] SavePromotionRequest request, CancellationToken ct) =>
        Ok(await promotions.UpdateAsync(User.GetUserId(), id, request, ct));

    [Authorize(Roles = RoleNames.Administrateur)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await promotions.DeleteAsync(User.GetUserId(), id, ct);
        return NoContent();
    }

    // Vérification d'un code : ouverte à toute personne connectée (le client au moment de réserver).
    [Authorize]
    [HttpGet("check")]
    public async Task<ActionResult<PromoCheckResult>> Check([FromQuery] string? code, CancellationToken ct) =>
        Ok(await promotions.CheckCodeAsync(code, ct));
}
