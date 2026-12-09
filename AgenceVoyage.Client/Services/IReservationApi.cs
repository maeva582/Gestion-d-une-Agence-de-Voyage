using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Shared.Reservations.Dtos;

namespace AgenceVoyage.Client.Services;

/// <summary>
/// Tout ce que le client WPF demande au serveur. Les ViewModels ne connaissent que cette interface :
/// on peut donc les tester ou changer de serveur sans toucher aux écrans.
/// </summary>
public interface IReservationApi
{
    // Recherche et sièges
    Task<ResultatRechercheDto> RechercherAsync(CritereRechercheDto critere);
    Task<IReadOnlyList<SiegeEtatDto>> ObtenirSiegesAsync(int departId);

    // Réservation
    Task<ResultatApercuPrixDto> ApercuPrixAsync(CreerReservationDto demande);
    Task<ResultatCreationReservationDto> CreerReservationAsync(CreerReservationDto demande);
    Task<ResultatOperationDto> SimulerPaiementAsync(int reservationId);

    // Mes réservations
    Task<IReadOnlyList<ReservationDto>> ListerReservationsAsync();
    Task<ApercuAnnulationDto> ApercuAnnulationAsync(int reservationId);
    Task<ResultatAnnulationDto> AnnulerAsync(int reservationId);
    Task<ResultatOperationDto> ModifierSiegesAsync(int reservationId, ModifierSiegesDto demande);

    // Historique et avis
    Task<IReadOnlyList<HistoriqueVoyageDto>> ListerHistoriqueAsync();
    Task<ResultatOperationDto> DeposerAvisAsync(DeposerAvisDto demande);

    // Liste d'attente
    Task<ResultatOperationDto> InscrireListeAttenteAsync(InscriptionListeAttenteDto demande);
    Task<IReadOnlyList<ListeAttenteDto>> ListerListeAttenteAsync();
    Task<ResultatOperationDto> QuitterListeAttenteAsync(int inscriptionId);

    // Passagers fréquents
    Task<IReadOnlyList<PassagerFrequentDto>> ListerPassagersFrequentsAsync();
    Task<ResultatOperationDto> AjouterPassagerFrequentAsync(AjouterPassagerFrequentDto demande);
}
