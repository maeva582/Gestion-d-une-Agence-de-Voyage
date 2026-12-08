using AgenceVoyage.Server.Security;
using AgenceVoyage.Server.Services;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgenceVoyage.Server.Controllers;

// Toutes les routes de ce contrôleur sont réservées à l'administrateur.
[ApiController]
[Route("api/accounts")]
[Authorize(Roles = RoleNames.Administrateur)]
public class AccountsController(AccountService accounts) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AccountDto>>> List(
        [FromQuery] string? search, [FromQuery] RoleUtilisateur? role, CancellationToken ct) =>
        Ok(await accounts.ListAsync(search, role, ct));

    [HttpPost("employees")]
    public async Task<ActionResult<AccountDto>> CreateEmployee(
        [FromBody] CreateEmployeeRequest request, CancellationToken ct) =>
        Ok(await accounts.CreateEmployeeAsync(User.GetUserId(), request, ct));

    [HttpPut("{id:guid}/role")]
    public async Task<ActionResult<AccountDto>> ChangeRole(
        Guid id, [FromBody] ChangeRoleRequest request, CancellationToken ct) =>
        Ok(await accounts.ChangeRoleAsync(User.GetUserId(), id, request.Role, ct));

    [HttpPut("{id:guid}/active")]
    public async Task<ActionResult<AccountDto>> SetActive(
        Guid id, [FromBody] SetActiveRequest request, CancellationToken ct) =>
        Ok(await accounts.SetActiveAsync(User.GetUserId(), id, request.Actif, ct));
}