using AgenceVoyage.Server.Paiements.Services;
using AgenceVoyage.Shared.Paiements.Dtos;
using AgenceVoyage.Shared.Paiements.Enums;
using Xunit;

namespace AgenceVoyage.Tests.Paiements;

public class SimulateurPaiementTests
{
	private readonly SimulateurPaiement _simulateur = new();

	private static DemandePaiementDto Demande(ModePaiement mode, string? telephone = null,
		string? carte = null, int montant = 33000, int minutesRestantes = 30) => new()
		{
			ReferenceReservation = "RES-TEST",
			MontantFcfa = montant,
			Mode = mode,
			Telephone = telephone,
			NumeroCarte = carte,
			ExpireLe = DateTime.Now.AddMinutes(minutesRestantes)
		};

	[Theory]
	[InlineData(ModePaiement.OrangeMoney, "690123456")]
	[InlineData(ModePaiement.MtnMobileMoney, "670123456")]
	public async Task Mobile_Money_valide_est_confirme(ModePaiement mode, string telephone)
	{
		var resultat = await _simulateur.DemanderPaiementAsync(Demande(mode, telephone));

		Assert.Equal(StatutPaiement.Confirme, resultat.Statut);
		Assert.False(string.IsNullOrEmpty(resultat.RefOperateur));
	}

	[Fact]
	public async Task Numero_qui_finit_par_000_simule_un_solde_insuffisant()
	{
		var resultat = await _simulateur.DemanderPaiementAsync(Demande(ModePaiement.OrangeMoney, "690123000"));

		Assert.Equal(StatutPaiement.Echoue, resultat.Statut);
	}

	[Theory]
	[InlineData("12345")]
	[InlineData("590123456")]
	[InlineData("69012345a")]
	public async Task Numero_invalide_est_refuse(string telephone)
	{
		var resultat = await _simulateur.DemanderPaiementAsync(Demande(ModePaiement.OrangeMoney, telephone));

		Assert.Equal(StatutPaiement.Echoue, resultat.Statut);
	}

	[Fact]
	public async Task Carte_valide_est_confirmee_et_carte_finissant_par_0000_refusee()
	{
		var ok = await _simulateur.DemanderPaiementAsync(Demande(ModePaiement.Carte, carte: "4111 1111 1111 1111"));
		var refus = await _simulateur.DemanderPaiementAsync(Demande(ModePaiement.Carte, carte: "4111111111110000"));

		Assert.Equal(StatutPaiement.Confirme, ok.Statut);
		Assert.Equal(StatutPaiement.Echoue, refus.Statut);
	}

	[Fact]
	public async Task Apres_30_minutes_le_paiement_expire()
	{
		var resultat = await _simulateur.DemanderPaiementAsync(
			Demande(ModePaiement.OrangeMoney, "690123456", minutesRestantes: -1));

		Assert.Equal(StatutPaiement.Expire, resultat.Statut);
	}
}