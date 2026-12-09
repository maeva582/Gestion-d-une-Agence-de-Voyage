using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Shared.Reservations.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace AgenceVoyage.Server.Controllers;

/// <summary>Création, consultation, modification et annulation des réservations du client connecté.</summary>
[ApiController]
[Route("api/reservations")]
public class ReservationsController : ControllerBase
{
    private readonly ServiceReservations _reservations;

    public ReservationsController(ServiceReservations reservations)
    {
        _reservations = reservations;
    }

    [HttpPost("apercu-prix")]
    public async Task<IActionResult> ApercuPrix([FromBody] CreerReservationDto demande) =>
        Ok(await _reservations.ApercuPrixAsync(demande));

    [HttpPost]
    public async Task<IActionResult> Creer([FromBody] CreerReservationDto demande) =>
        Ok(await _reservations.CreerAsync(demande));

    [HttpGet]
    public async Task<IActionResult> ListerMesReservations() =>
        Ok(await _reservations.ListerMesReservationsAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Obtenir(int id)
    {
        var reservation = await _reservations.ObtenirAsync(id);
        return reservation is null ? NotFound() : Ok(reservation);
    }

    [HttpGet("{id:int}/apercu-annulation")]
    public async Task<IActionResult> ApercuAnnulation(int id) =>
        Ok(await _reservations.ApercuAnnulationAsync(id));

    [HttpPost("{id:int}/annuler")]
    public async Task<IActionResult> Annuler(int id) =>
        Ok(await _reservations.AnnulerAsync(id));

    [HttpPost("{id:int}/modifier-sieges")]
    public async Task<IActionResult> ModifierSieges(int id, [FromBody] ModifierSiegesDto demande) =>
        Ok(await _reservations.ModifierSiegesAsync(id, demande.SiegeIds));

    /// <summary>
    /// Confirmation du paiement. En production, cette route est appelée par le module D (Paiements).
    /// Le client WPF l'utilise ici pour simuler un paiement réussi pendant la démonstration.
    /// </summary>
    [HttpPost("{id:int}/confirmer-paiement")]
    public async Task<IActionResult> ConfirmerPaiement(int id) =>
        Ok(await _reservations.ConfirmerPaiementAsync(id));
}
