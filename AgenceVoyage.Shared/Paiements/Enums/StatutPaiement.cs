namespace AgenceVoyage.Shared.Paiements.Enums;

/// <summary>
/// Cycle de vie d'un paiement.
/// Quand un paiement passe à « Confirme », la réservation (module C) passe à « Confirmee ».
/// </summary>
public enum StatutPaiement
{
	EnAttente = 0,   // demande envoyée, le client doit confirmer sur son téléphone
	Confirme = 1,    // l'opérateur a accepté le paiement
	Echoue = 2,      // refus de l'opérateur (solde insuffisant, numéro invalide...)
	Expire = 3,      // le délai de 30 minutes de la réservation est dépassé
	Rembourse = 4    // tout ou partie du montant a été rendu au client
}