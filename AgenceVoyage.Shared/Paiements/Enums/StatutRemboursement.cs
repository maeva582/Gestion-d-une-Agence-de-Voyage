namespace AgenceVoyage.Shared.Paiements.Enums;

/// <summary>
/// Cycle de vie d'un remboursement.
/// Au-delà de 50 000 FCFA, l'administrateur doit valider avant le versement.
/// </summary>
public enum StatutRemboursement
{
	EnAttenteValidation = 0, // gros remboursement : attend l'accord de l'administrateur
	AVerser = 1,             // accepté, le comptable peut verser l'argent
	Verse = 2,               // l'argent a été rendu au client
	Refuse = 3               // refusé par l'administrateur
}