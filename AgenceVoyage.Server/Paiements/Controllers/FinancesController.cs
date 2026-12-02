using AgenceVoyage.Server.Paiements.Services;
using AgenceVoyage.Shared.Paiements.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgenceVoyage.Server.Paiements.Controllers;

/// <summary>
/// Routes du module D. Le comptable voit les paiements et gère les remboursements ;
/// le contrôleur voit les billets et les valide à la montée dans le bus.
/// </summary>
[ApiController]
[Route("api/finances")]
[Authorize]
public class FinancesController : ControllerBase
{
    private const string RolesComptabilite = "Comptable,Administrateur";
    private const string RolesControle = "Controleur,Administrateur";

    private readonly ServiceFinances _finances;

    public FinancesController(ServiceFinances finances)
    {
        _finances = finances;
    }

    // ---------------- Comptable ----------------

    [HttpGet("resume")]
    [Authorize(Roles = RolesComptabilite)]
    public async Task<ResumeFinancesDto> Resume() => await _finances.ResumeAsync();

    [HttpGet("paiements")]
    [Authorize(Roles = RolesComptabilite)]
    public async Task<List<LignePaiementDto>> Paiements() => await _finances.PaiementsAsync();

    [HttpGet("remboursements")]
    [Authorize(Roles = RolesComptabilite)]
    public async Task<List<LigneRemboursementDto>> Remboursements() => await _finances.RemboursementsAsync();

    [HttpPost("remboursements/{id:guid}/valider")]
    [Authorize(Roles = RolesComptabilite)]
    public ResultatActionDto Valider(Guid id) => _finances.ValiderRemboursement(id, User.IsInRole("Administrateur"));

    [HttpPost("remboursements/{id:guid}/refuser")]
    [Authorize(Roles = RolesComptabilite)]
    public ResultatActionDto Refuser(Guid id) => _finances.RefuserRemboursement(id, User.IsInRole("Administrateur"));

    [HttpPost("remboursements/{id:guid}/verser")]
    [Authorize(Roles = RolesComptabilite)]
    public ResultatActionDto Verser(Guid id) => _finances.MarquerVerse(id);

    // ---------------- Contrôleur ----------------

    [HttpGet("billets")]
    [Authorize(Roles = RolesControle)]
    public async Task<List<BilletDto>> Billets() => await _finances.BilletsAsync();

    [HttpPost("billets/valider")]
    [Authorize(Roles = RolesControle)]
    public ResultatValidationBilletDto ValiderBillet(ValiderBilletRequeteDto requete) => _finances.ValiderBillet(requete);

    [HttpGet("billets/{numero}/qr")]
    [Authorize(Roles = RolesControle)]
    public IActionResult ImageQr(string numero)
    {
        byte[]? png = _finances.ImageQr(numero);
        return png is null ? NotFound() : File(png, "image/png");
    }
}
