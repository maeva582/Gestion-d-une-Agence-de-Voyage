using AgenceVoyage.Shared.Paiements.Dtos;
using AgenceVoyage.Shared.Paiements.Enums;

namespace AgenceVoyage.Server.Paiements.Services;

/// <summary>
/// Faux opérateur de paiement pour le développement et la démonstration.
/// Règles du simulateur (pour pouvoir montrer un succès et un échec) :
/// - Mobile Money : numéro de 9 chiffres commençant par 6 ;
///   un numéro qui se termine par 000 simule un solde insuffisant ;
/// - carte : numéro de 16 chiffres ; une carte qui se termine par 0000 est refusée ;
/// - si le délai de 30 minutes de la réservation est dépassé, le paiement expire.
/// </summary>
public class SimulateurPaiement : IPasserellePaiement
{
	private readonly TimeProvider _horloge;
	private readonly TimeSpan _delaiSimule;

	/// <param name="horloge">Horloge (remplaçable dans les tests). Par défaut : l'heure du système.</param>
	/// <param name="delaiSimule">Attente pour imiter la confirmation sur le téléphone. Par défaut : aucune.</param>
	public SimulateurPaiement(TimeProvider? horloge = null, TimeSpan? delaiSimule = null)
	{
		_horloge = horloge ?? TimeProvider.System;
		_delaiSimule = delaiSimule ?? TimeSpan.Zero;
	}

	public async Task<ResultatPaiementDto> DemanderPaiementAsync(DemandePaiementDto demande, CancellationToken annulation = default)
	{
		ArgumentNullException.ThrowIfNull(demande);

		if (_delaiSimule > TimeSpan.Zero)
			await Task.Delay(_delaiSimule, annulation);

		var maintenant = _horloge.GetLocalNow().DateTime;

		if (demande.MontantFcfa <= 0)
			return Echec("Le montant à payer doit être supérieur à 0.", maintenant);

		if (maintenant > demande.ExpireLe)
			return Resultat(StatutPaiement.Expire, null,
				"Le délai de 30 minutes est dépassé : la réservation est annulée et les sièges sont libérés.",
				maintenant);

		return demande.Mode switch
		{
			ModePaiement.OrangeMoney or ModePaiement.MtnMobileMoney => PayerMobileMoney(demande, maintenant),
			ModePaiement.Carte => PayerCarte(demande, maintenant),
			_ => Echec("Mode de paiement inconnu.", maintenant)
		};
	}

	private static ResultatPaiementDto PayerMobileMoney(DemandePaiementDto demande, DateTime maintenant)
	{
		var telephone = demande.Telephone?.Trim() ?? string.Empty;

		if (!EstNumeroMobileValide(telephone))
			return Echec("Numéro Mobile Money invalide : 9 chiffres commençant par 6.", maintenant);

		if (telephone.EndsWith("000"))
			return Echec("Solde insuffisant (simulation).", maintenant);

		return Resultat(StatutPaiement.Confirme, NouvelleReference("MM"),
			$"Paiement de {demande.MontantFcfa} FCFA confirmé.", maintenant);
	}

	private static ResultatPaiementDto PayerCarte(DemandePaiementDto demande, DateTime maintenant)
	{
		var carte = demande.NumeroCarte?.Replace(" ", string.Empty) ?? string.Empty;

		if (carte.Length != 16 || !carte.All(char.IsAsciiDigit))
			return Echec("Numéro de carte invalide : 16 chiffres.", maintenant);

		if (carte.EndsWith("0000"))
			return Echec("Carte refusée par la banque (simulation).", maintenant);

		return Resultat(StatutPaiement.Confirme, NouvelleReference("CB"),
			$"Paiement de {demande.MontantFcfa} FCFA confirmé.", maintenant);
	}

	public static bool EstNumeroMobileValide(string telephone) =>
		telephone.Length == 9 && telephone[0] == '6' && telephone.All(char.IsAsciiDigit);

	private static string NouvelleReference(string prefixe) =>
		$"SIM-{prefixe}-{Guid.NewGuid():N}"[..19].ToUpperInvariant();

	private static ResultatPaiementDto Echec(string message, DateTime maintenant) =>
		Resultat(StatutPaiement.Echoue, null, message, maintenant);

	private static ResultatPaiementDto Resultat(StatutPaiement statut, string? reference, string message, DateTime maintenant) =>
		new()
		{
			Statut = statut,
			RefOperateur = reference,
			Message = message,
			DateTraitement = maintenant
		};
}