namespace AgenceVoyage.Shared.Paiements.Enums;

/// <summary>
/// Pourquoi le client est remboursé. Le motif décide de la règle appliquée.
/// </summary>
public enum MotifRemboursement
{
	/// <summary>Le client annule : 80 %, 50 % ou 0 % selon le délai avant le départ.</summary>
	AnnulationClient = 0,

	/// <summary>L'agence annule le départ ou le bus tombe en panne : 100 %.</summary>
	AnnulationAgence = 1
}