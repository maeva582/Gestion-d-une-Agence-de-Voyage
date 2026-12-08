using AgenceVoyage.Shared.Paiements.Dtos;

namespace AgenceVoyage.Server.Paiements.Services;

/// <summary>
/// Point d'entrée vers l'opérateur de paiement (Orange Money, MTN MoMo, carte).
/// Pendant le développement, on utilise <see cref="SimulateurPaiement"/>.
/// Plus tard, une vraie passerelle (API d'un agrégateur) implémentera la même interface,
/// sans rien changer dans le reste du code.
/// </summary>
public interface IPasserellePaiement
{
	Task<ResultatPaiementDto> DemanderPaiementAsync(DemandePaiementDto demande, CancellationToken annulation = default);
}