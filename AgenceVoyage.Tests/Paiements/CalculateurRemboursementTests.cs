using AgenceVoyage.Server.Paiements.Services;
using AgenceVoyage.Shared.Paiements.Dtos;
using AgenceVoyage.Shared.Paiements.Enums;
using AgenceVoyage.Shared;
using Xunit;

namespace AgenceVoyage.Tests.Paiements;

public class CalculateurRemboursementTests
{
	private readonly CalculateurRemboursement _calculateur = new();
	private static readonly DateTime Depart = new(2026, 12, 10, 8, 0, 0);

	private ResultatRemboursementDto Annuler(int montant, double heuresAvantDepart,
		MotifRemboursement motif = MotifRemboursement.AnnulationClient) =>
		_calculateur.Calculer(new DemandeRemboursementDto
		{
			MontantPayeFcfa = montant,
			DateDepart = Depart,
			DateAnnulation = Depart.AddHours(-heuresAvantDepart),
			Motif = motif
		});

	[Theory]
	[InlineData(72, 80, 26400)]   // plus de 48 h
	[InlineData(48, 50, 16500)]   // 48 h pile : tranche 50 %
	[InlineData(24, 50, 16500)]
	[InlineData(12, 50, 16500)]   // 12 h pile : encore 50 %
	[InlineData(11.9, 0, 0)]      // moins de 12 h
	[InlineData(-1, 0, 0)]        // après le départ
	public void Annulation_par_le_client_selon_le_delai(double heures, int pourcentage, int montant)
	{
		var resultat = Annuler(33000, heures);

		Assert.Equal(pourcentage, resultat.PourcentageRembourse);
		Assert.Equal(montant, resultat.MontantRembourseFcfa);
	}

	[Fact]
	public void Annulation_par_l_agence_rembourse_100_pourcent_meme_au_dernier_moment()
	{
		var resultat = Annuler(33000, 1, MotifRemboursement.AnnulationAgence);

		Assert.Equal(100, resultat.PourcentageRembourse);
		Assert.Equal(33000, resultat.MontantRembourseFcfa);
	}

	[Fact]
	public void Au_dela_de_50000_FCFA_l_administrateur_doit_valider()
	{
		var resultat = Annuler(70000, 72); // 80 % = 56 000

		Assert.True(resultat.NecessiteValidationAdmin);
		Assert.Equal(StatutRemboursement.EnAttente, resultat.StatutInitial);
	}

	[Fact]
	public void A_50000_FCFA_pile_pas_besoin_de_validation()
	{
		var resultat = Annuler(62500, 72); // 80 % = 50 000

		Assert.False(resultat.NecessiteValidationAdmin);
		Assert.Equal(StatutRemboursement.Valide, resultat.StatutInitial);
	}

	[Fact]
	public void Un_montant_negatif_est_refuse()
	{
		Assert.Throws<ArgumentException>(() => Annuler(-1, 72));
	}
}