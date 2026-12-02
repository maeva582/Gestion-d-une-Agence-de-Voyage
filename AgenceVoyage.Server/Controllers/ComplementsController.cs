using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Shared.Reservations.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace AgenceVoyage.Server.Controllers;

/// <summary>Historique des voyages et avis.</summary>
[ApiController]
[Route("api")]
public class HistoriqueEtAvisController : ControllerBase
{
    private readonly ServiceAvis _avis;

    public HistoriqueEtAvisController(ServiceAvis avis)
    {
        _avis = avis;
    }

    [HttpGet("historique")]
    public async Task<IActionResult> Historique() =>
        Ok(await _avis.ListerHistoriqueAsync());

    [HttpGet("avis")]
    public async Task<IActionResult> MesAvis() =>
        Ok(await _avis.ListerMesAvisAsync());

    [HttpPost("avis")]
    public async Task<IActionResult> Deposer([FromBody] DeposerAvisDto demande) =>
        Ok(await _avis.DeposerAsync(demande));
}

/// <summary>Liste d'attente des départs complets.</summary>
[ApiController]
[Route("api/liste-attente")]
public class ListeAttenteController : ControllerBase
{
    private readonly ServiceListeAttente _listeAttente;

    public ListeAttenteController(ServiceListeAttente listeAttente)
    {
        _listeAttente = listeAttente;
    }

    [HttpGet]
    public async Task<IActionResult> Lister() =>
        Ok(await _listeAttente.ListerMesInscriptionsAsync());

    [HttpPost]
    public async Task<IActionResult> Inscrire([FromBody] InscriptionListeAttenteDto demande) =>
        Ok(await _listeAttente.InscrireAsync(demande));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Quitter(int id) =>
        Ok(await _listeAttente.QuitterAsync(id));
}

/// <summary>Passagers fréquents du client.</summary>
[ApiController]
[Route("api/passagers-frequents")]
public class PassagersFrequentsController : ControllerBase
{
    private readonly ServicePassagersFrequents _passagers;

    public PassagersFrequentsController(ServicePassagersFrequents passagers)
    {
        _passagers = passagers;
    }

    [HttpGet]
    public async Task<IActionResult> Lister() =>
        Ok(await _passagers.ListerAsync());

    [HttpPost]
    public async Task<IActionResult> Ajouter([FromBody] AjouterPassagerFrequentDto demande) =>
        Ok(await _passagers.AjouterAsync(demande));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Supprimer(int id) =>
        Ok(await _passagers.SupprimerAsync(id));
}
