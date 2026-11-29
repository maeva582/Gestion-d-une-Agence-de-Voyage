using AgenceVoyage.Shared.Paiements.Enums;

namespace AgenceVoyage.Shared.Paiements.Dtos;

/// <summary>Demande de paiement envoyée à l'opérateur (ou au simulateur).</summary>
public class DemandePaiementDto
{
	/// <summary>Référence de la réservation (module C).</summary>
	public string ReferenceReservation { get; set; } = string.Empty;

	/// <summary>Montant total à payer, en FCFA (calculé par le module C).</summary>
	public int MontantFcfa { get; set; }

	public ModePaiement Mode { get; set; }

	/// <summary>Numéro Mobile Money (9 chiffres, ex. 690000001). Vide pour la carte.</summary>
	public string? Telephone { get; set; }

	/// <summary>Numéro de carte (16 chiffres). Vide pour Mobile Money.</summary>
	public string? NumeroCarte { get; set; }

	/// <summary>Fin du blocage des sièges : au-delà, le paiement est refusé.</summary>
	public DateTime ExpireLe { get; set; }
}

/// <summary>Réponse de l'opérateur (ou du simulateur).</summary>
public class ResultatPaiementDto
{
	public StatutPaiement Statut { get; set; }

	/// <summary>Référence donnée par l'opérateur, à garder pour les remboursements.</summary>
	public string? RefOperateur { get; set; }

	/// <summary>Message à afficher au client.</summary>
	public string Message { get; set; } = string.Empty;

	public DateTime DateTraitement { get; set; }
}