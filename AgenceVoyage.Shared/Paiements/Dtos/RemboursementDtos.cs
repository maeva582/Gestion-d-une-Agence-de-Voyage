using AgenceVoyage.Shared.Paiements.Enums;

namespace AgenceVoyage.Shared.Paiements.Dtos;

/// <summary>Données nécessaires pour calculer un remboursement.</summary>
public class DemandeRemboursementDto
{
	/// <summary>Montant réellement payé par le client, en FCFA.</summary>
	public int MontantPayeFcfa { get; set; }

	/// <summary>Date et heure du départ (fournies par le module B).</summary>
	public DateTime DateDepart { get; set; }

	/// <summary>Date et heure de la demande d'annulation.</summary>
	public DateTime DateAnnulation { get; set; }

	public MotifRemboursement Motif { get; set; }
}

/// <summary>Résultat du calcul, prêt à être affiché au client ou au comptable.</summary>
public class ResultatRemboursementDto
{
	public int PourcentageRembourse { get; set; }
	public int MontantRembourseFcfa { get; set; }

	/// <summary>Vrai si le montant dépasse 50 000 FCFA : l'administrateur doit valider.</summary>
	public bool NecessiteValidationAdmin { get; set; }

	/// <summary>Statut de départ du remboursement (rien à créer si le montant est 0).</summary>
	public StatutRemboursement StatutInitial { get; set; }

	/// <summary>Phrase courte qui explique la règle appliquée.</summary>
	public string Explication { get; set; } = string.Empty;
}