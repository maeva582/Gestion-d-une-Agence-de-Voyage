namespace AgenceVoyage.Shared.Paiements.Dtos;

/// <summary>Informations nécessaires pour créer le billet d'un passager.</summary>
public class DemandeBilletDto
{
	/// <summary>Référence de la réservation (module C).</summary>
	public string ReferenceReservation { get; set; } = string.Empty;

	public string NomPassager { get; set; } = string.Empty;

	/// <summary>Identifiant du départ (module B).</summary>
	public Guid DepartId { get; set; }

	public DateTime DateDepart { get; set; }

	/// <summary>Trajet affiché sur le billet, ex. « Yaoundé → Douala ».</summary>
	public string Trajet { get; set; } = string.Empty;

	/// <summary>Numéro du siège. Vide pour un bébé sur les genoux d'un adulte.</summary>
	public int? NumeroSiege { get; set; }
}

/// <summary>Billet d'un passager, tel qu'il est affiché, imprimé ou envoyé.</summary>
public class BilletDto
{
	/// <summary>Numéro lisible du billet, ex. HV-20261210-7K3P.</summary>
	public string Numero { get; set; } = string.Empty;

	/// <summary>Texte contenu dans le QR code (numéro + départ + signature).</summary>
	public string CodeQr { get; set; } = string.Empty;

	public string ReferenceReservation { get; set; } = string.Empty;
	public string NomPassager { get; set; } = string.Empty;
	public Guid DepartId { get; set; }
	public DateTime DateDepart { get; set; }
	public string Trajet { get; set; } = string.Empty;
	public int? NumeroSiege { get; set; }

	/// <summary>Valide, Embarque, Absent ou Annule (énumération commune du module A).</summary>
	public StatutBillet Statut { get; set; } = StatutBillet.Valide;

	/// <summary>Date de la validation par le contrôleur, s'il y en a eu une.</summary>
	public DateTime? ValideLe { get; set; }
}

/// <summary>Réponse affichée au contrôleur après le scan ou la saisie d'un billet.</summary>
public class ResultatValidationBilletDto
{
	/// <summary>Vrai si le passager peut monter dans le bus.</summary>
	public bool Accepte { get; set; }

	/// <summary>Message à afficher au contrôleur.</summary>
	public string Message { get; set; } = string.Empty;

	public string? Numero { get; set; }
	public string? NomPassager { get; set; }
	public int? NumeroSiege { get; set; }
}