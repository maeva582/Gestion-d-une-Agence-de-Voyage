using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Shared.Reservations.Contrats;
using Microsoft.AspNetCore.Mvc;

namespace AgenceVoyage.Server.Controllers;

/// <summary>Recherche de voyages, détail d'un départ et plan des sièges.</summary>
[ApiController]
[Route("api/voyages")]
public class VoyagesController : ControllerBase
{
    private readonly ServiceRechercheVoyage _recherche;
    private readonly ServiceSieges _sieges;
    private readonly IDepartService _departs;
    private readonly IContexteUtilisateur _contexte;

    public VoyagesController(ServiceRechercheVoyage recherche, ServiceSieges sieges,
        IDepartService departs, IContexteUtilisateur contexte)
    {
        _recherche = recherche;
        _sieges = sieges;
        _departs = departs;
        _contexte = contexte;
    }

    [HttpPost("recherche")]
    public async Task<IActionResult> Rechercher([FromBody] CritereRechercheDto critere) =>
        Ok(await _recherche.RechercherAsync(critere));

    [HttpGet("{departId:int}")]
    public async Task<IActionResult> ObtenirDepart(int departId)
    {
        var depart = await _departs.ObtenirAsync(departId);
        return depart is null ? NotFound() : Ok(depart);
    }

    [HttpGet("{departId:int}/sieges")]
    public async Task<IActionResult> ObtenirSieges(int departId) =>
        Ok(await _sieges.ObtenirPlanAsync(departId, _contexte.ClientId));
}
