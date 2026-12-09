using AgenceVoyage.Server.Paiements.Services;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Paiements.Dtos;
using Xunit;

namespace AgenceVoyage.Tests.Paiements;

public class GenerateurBilletTests
{
	private const string Cle = "cle-de-test-pour-les-billets-2026";
	private static readonly Guid Depart = Guid.NewGuid();

	private readonly GenerateurBillet _generateur = new(Cle);

	private static DemandeBilletDto Demande(string nom = "Aïcha Bello", int? siege = 12) => new()
	{
		ReferenceReservation = "RES-001",
		NomPassager = nom,
		DepartId = Depart,
		DateDepart = new DateTime(2026, 12, 10, 8, 0, 0),
		Trajet = "Yaoundé → Ngaoundéré",
		NumeroSiege = siege
	};

	[Fact]
	public void Le_numero_contient_le_prefixe_et_la_date_du_depart()
	{
		var billet = _generateur.Generer(Demande());

		Assert.Matches(@"^HV-20261210-[2-9A-HJ-NP-Z]{4}$", billet.Numero);
	}

	[Fact]
	public void Un_nouveau_billet_est_valide_et_garde_les_informations_du_passager()
	{
		var billet = _generateur.Generer(Demande());

		Assert.Equal(StatutBillet.Valide, billet.Statut);
		Assert.Equal("Aïcha Bello", billet.NomPassager);
		Assert.Equal(12, billet.NumeroSiege);
		Assert.Equal(Depart, billet.DepartId);
	}

	[Fact]
	public void Deux_billets_ont_des_numeros_differents()
	{
		var numeros = Enumerable.Range(0, 200).Select(_ => _generateur.Generer(Demande()).Numero).ToList();

		Assert.Equal(numeros.Count, numeros.Distinct().Count());
	}

	[Fact]
	public void Le_code_QR_d_un_vrai_billet_est_reconnu()
	{
		var billet = _generateur.Generer(Demande());

		bool ok = _generateur.LireCodeQr(billet.CodeQr, out string numero, out Guid depart);

		Assert.True(ok);
		Assert.Equal(billet.Numero, numero);
		Assert.Equal(Depart, depart);
	}

	[Fact]
	public void Un_code_QR_modifie_est_refuse()
	{
		var billet = _generateur.Generer(Demande());
		// Un fraudeur change le numéro du billet dans le QR code
		string falsifie = billet.CodeQr.Replace(billet.Numero, "HV-20261210-AAAA");

		Assert.False(_generateur.LireCodeQr(falsifie, out _, out _));
	}

	[Fact]
	public void Un_code_QR_signe_avec_une_autre_cle_est_refuse()
	{
		var autreServeur = new GenerateurBillet("une-autre-cle-secrete-tres-longue");
		var billet = autreServeur.Generer(Demande());

		Assert.False(_generateur.LireCodeQr(billet.CodeQr, out _, out _));
	}

	[Theory]
	[InlineData("")]
	[InlineData("n'importe quoi")]
	[InlineData("HV1|HV-20261210-AAAA|pas-un-guid|0123456789ABCDEF")]
	public void Un_texte_qui_n_est_pas_un_billet_est_refuse(string texte)
	{
		Assert.False(_generateur.LireCodeQr(texte, out _, out _));
	}

	[Fact]
	public void Un_billet_sans_nom_de_passager_est_refuse()
	{
		Assert.Throws<ArgumentException>(() => _generateur.Generer(Demande(nom: " ")));
	}
}