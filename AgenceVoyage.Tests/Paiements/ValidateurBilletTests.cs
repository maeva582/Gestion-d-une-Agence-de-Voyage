using AgenceVoyage.Server.Paiements.Services;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Paiements.Dtos;
using Xunit;

namespace AgenceVoyage.Tests.Paiements;

public class ValidateurBilletTests
{
	private static readonly Guid Depart = Guid.NewGuid();

	private readonly GenerateurBillet _generateur = new("cle-de-test-pour-les-billets-2026");
	private readonly ValidateurBillet _validateur;
	private readonly BilletDto _billet;

	public ValidateurBilletTests()
	{
		_validateur = new ValidateurBillet(_generateur);
		_billet = _generateur.Generer(new DemandeBilletDto
		{
			ReferenceReservation = "RES-001",
			NomPassager = "Aïcha Bello",
			DepartId = Depart,
			DateDepart = new DateTime(2026, 12, 10, 8, 0, 0),
			Trajet = "Yaoundé → Ngaoundéré",
			NumeroSiege = 12
		});
	}

	// Remplace la base de données : trouve le billet seulement si le numéro correspond.
	private BilletDto? Trouver(string numero) => numero == _billet.Numero ? _billet : null;

	[Fact]
	public void Un_billet_valide_est_accepte_et_passe_a_embarque()
	{
		var resultat = _validateur.ValiderQr(_billet.CodeQr, Depart, Trouver);

		Assert.True(resultat.Accepte);
		Assert.Contains("siège 12", resultat.Message);
		Assert.Equal(StatutBillet.Embarque, _billet.Statut);
		Assert.NotNull(_billet.ValideLe);
	}

	[Fact]
	public void Un_billet_ne_peut_pas_servir_deux_fois()
	{
		_validateur.ValiderQr(_billet.CodeQr, Depart, Trouver);

		var deuxiemeFois = _validateur.ValiderQr(_billet.CodeQr, Depart, Trouver);

		Assert.False(deuxiemeFois.Accepte);
		Assert.Contains("déjà utilisé", deuxiemeFois.Message);
	}

	[Fact]
	public void Un_billet_pour_un_autre_depart_est_refuse()
	{
		var resultat = _validateur.ValiderQr(_billet.CodeQr, Guid.NewGuid(), Trouver);

		Assert.False(resultat.Accepte);
		Assert.Contains("autre départ", resultat.Message);
		Assert.Equal(StatutBillet.Valide, _billet.Statut);
	}

	[Theory]
	[InlineData(StatutBillet.Annule, "annulé")]
	[InlineData(StatutBillet.Absent, "absent")]
	public void Un_billet_annule_ou_absent_est_refuse(StatutBillet statut, string motCle)
	{
		_billet.Statut = statut;

		var resultat = _validateur.ValiderQr(_billet.CodeQr, Depart, Trouver);

		Assert.False(resultat.Accepte);
		Assert.Contains(motCle, resultat.Message);
	}

	[Fact]
	public void Un_QR_code_falsifie_est_refuse()
	{
		string falsifie = _billet.CodeQr[..^1] + (_billet.CodeQr[^1] == 'A' ? 'B' : 'A');

		var resultat = _validateur.ValiderQr(falsifie, Depart, Trouver);

		Assert.False(resultat.Accepte);
		Assert.Contains("falsifié", resultat.Message);
	}

	[Fact]
	public void La_saisie_du_numero_a_la_main_fonctionne_meme_en_minuscules()
	{
		var resultat = _validateur.ValiderNumero(_billet.Numero.ToLowerInvariant(), Depart, Trouver);

		Assert.True(resultat.Accepte);
	}

	[Fact]
	public void Un_numero_inconnu_est_refuse()
	{
		var resultat = _validateur.ValiderNumero("HV-20261210-ZZZZ", Depart, Trouver);

		Assert.False(resultat.Accepte);
		Assert.Contains("introuvable", resultat.Message);
	}
}