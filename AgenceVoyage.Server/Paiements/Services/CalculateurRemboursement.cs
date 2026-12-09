using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Paiements.Dtos;
using AgenceVoyage.Shared.Paiements.Enums;

namespace AgenceVoyage.Server.Paiements.Services;

/// <summary>
/// Calcule le montant remboursé selon les règles de gestion du rapport :
/// - annulation par le client : plus de 48 h avant le départ, 80 % ;
///   entre 48 h et 12 h, 50 % ; moins de 12 h (ou après le départ), 0 % ;
/// - annulation ou panne côté agence : 100 % ;
/// - au-delà de 50 000 FCFA, l'administrateur doit valider.
/// Tous les montants sont en FCFA (nombres entiers).
/// </summary>
public class CalculateurRemboursement
{
	public const int HeuresRemboursementMax = 48;
	public const int HeuresRemboursementPartiel = 12;
	public const int PourcentageAnnulationTot = 80;
	public const int PourcentageAnnulationTardive = 50;
	public const int PourcentageAnnulationAgence = 100;
	public const int SeuilValidationAdminFcfa = 50000;

	public ResultatRemboursementDto Calculer(DemandeRemboursementDto demande)
	{
		ArgumentNullException.ThrowIfNull(demande);

		if (demande.MontantPayeFcfa < 0)
			throw new ArgumentException("Le montant payé ne peut pas être négatif.", nameof(demande));

		var (pourcentage, explication) = demande.Motif switch
		{
			MotifRemboursement.AnnulationAgence =>
				(PourcentageAnnulationAgence, "Annulation ou panne côté agence : remboursement intégral."),
			MotifRemboursement.AnnulationClient =>
				PourcentageClient(demande.DateDepart - demande.DateAnnulation),
			_ => throw new ArgumentOutOfRangeException(nameof(demande), "Motif de remboursement inconnu.")
		};

		int montant = Arrondir(demande.MontantPayeFcfa * pourcentage / 100m);
		bool validationAdmin = montant > SeuilValidationAdminFcfa;

		return new ResultatRemboursementDto
		{
			PourcentageRembourse = pourcentage,
			MontantRembourseFcfa = montant,
			NecessiteValidationAdmin = validationAdmin,
			StatutInitial = validationAdmin
				? StatutRemboursement.EnAttente
				: StatutRemboursement.Valide,
			Explication = explication
		};
	}

	private static (int Pourcentage, string Explication) PourcentageClient(TimeSpan delaiAvantDepart)
	{
		// « Plus de 48 heures » : strictement supérieur. 48 h pile tombe dans la tranche 50 %.
		if (delaiAvantDepart > TimeSpan.FromHours(HeuresRemboursementMax))
			return (PourcentageAnnulationTot, "Annulation plus de 48 h avant le départ : 80 % remboursé.");

		// « Entre 48 et 12 heures » : 12 h pile est encore remboursé à 50 %.
		if (delaiAvantDepart >= TimeSpan.FromHours(HeuresRemboursementPartiel))
			return (PourcentageAnnulationTardive, "Annulation entre 48 h et 12 h avant le départ : 50 % remboursé.");

		return (0, "Annulation moins de 12 h avant le départ : aucun remboursement.");
	}

	private static int Arrondir(decimal montant) =>
		(int)Math.Round(montant, MidpointRounding.AwayFromZero);
}