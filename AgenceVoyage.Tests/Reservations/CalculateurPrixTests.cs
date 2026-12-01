using AgenceVoyage.Shared;
using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Enums;
using Xunit;

namespace AgenceVoyage.Tests.Reservations;

public class CalculateurPrixTests
{
    private readonly CalculateurPrix _calculateur = new();

    private static PassagerPrixDto Passager(CategoriePassager categorie, decimal poidsKg = 0) =>
        new() { Categorie = categorie, PoidsSouteKg = poidsKg };

    private static DemandePrixDto Demande(int tarifAdulte, params PassagerPrixDto[] passagers) =>
        new() { TarifAdulteFcfa = tarifAdulte, Passagers = passagers.ToList() };

    private static PassagerPrixDto[] Adultes(int nombre) =>
        Enumerable.Range(0, nombre).Select(_ => Passager(CategoriePassager.Adulte)).ToArray();

    [Fact]
    public void Adulte_paie_le_plein_tarif()
    {
        var resultat = _calculateur.Calculer(Demande(60000, Passager(CategoriePassager.Adulte)));

        Assert.Equal(60000, resultat.TotalFcfa);
    }

    [Fact]
    public void Enfant_paie_la_moitie_du_tarif()
    {
        var resultat = _calculateur.Calculer(Demande(60000,
            Passager(CategoriePassager.Adulte),
            Passager(CategoriePassager.Enfant)));

        Assert.Equal(30000, resultat.Lignes[1].TarifFcfa);
        Assert.Equal(90000, resultat.TotalFcfa);
    }

    [Fact]
    public void Bebe_est_gratuit()
    {
        var resultat = _calculateur.Calculer(Demande(60000,
            Passager(CategoriePassager.Adulte),
            Passager(CategoriePassager.Bebe)));

        Assert.Equal(0, resultat.Lignes[1].TarifFcfa);
        Assert.Equal(60000, resultat.TotalFcfa);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(20, 0, 0)]
    [InlineData(20.5, 1, 1000)]
    [InlineData(25, 5, 5000)]
    [InlineData(30, 10, 10000)]
    public void Supplement_bagage_au_dela_de_20_kg(double poids, int kgAttendus, int supplementAttendu)
    {
        var resultat = _calculateur.Calculer(Demande(10000,
            Passager(CategoriePassager.Adulte, (decimal)poids)));

        Assert.Equal(kgAttendus, resultat.Lignes[0].KgSupplementaires);
        Assert.Equal(supplementAttendu, resultat.Lignes[0].SupplementBagagesFcfa);
    }

    [Fact]
    public void Exemple_de_la_maquette_adulte_VIP_avec_25_kg()
    {
        var resultat = _calculateur.Calculer(Demande(60000,
            Passager(CategoriePassager.Adulte, 25)));

        Assert.Equal(5000, resultat.TotalSupplementsFcfa);
        Assert.Equal(65000, resultat.TotalFcfa);
    }

    [Fact]
    public void Groupe_de_10_passagers_payants_a_10_pourcent_de_remise()
    {
        var resultat = _calculateur.Calculer(Demande(10000, Adultes(10)));

        Assert.Equal(TypeRemise.Groupe, resultat.TypeRemise);
        Assert.Equal(10000, resultat.MontantRemiseFcfa);
        Assert.Equal(90000, resultat.TotalFcfa);
    }

    [Fact]
    public void Les_bebes_ne_comptent_pas_dans_le_groupe()
    {
        var passagers = Adultes(9).Append(Passager(CategoriePassager.Bebe)).ToArray();

        var resultat = _calculateur.Calculer(Demande(10000, passagers));

        Assert.Equal(TypeRemise.Aucune, resultat.TypeRemise);
        Assert.Equal(90000, resultat.TotalFcfa);
    }

    [Fact]
    public void Le_code_promo_est_applique_quand_il_est_meilleur_que_la_remise_de_groupe()
    {
        var demande = Demande(10000, Adultes(10));
        demande.PourcentagePromo = 20;

        var resultat = _calculateur.Calculer(demande);

        Assert.Equal(TypeRemise.CodePromo, resultat.TypeRemise);
        Assert.Equal(20000, resultat.MontantRemiseFcfa);
        Assert.Equal(80000, resultat.TotalFcfa);
    }

    [Fact]
    public void La_remise_de_groupe_est_gardee_quand_elle_est_meilleure_que_le_code_promo()
    {
        var demande = Demande(10000, Adultes(10));
        demande.PourcentagePromo = 5;

        var resultat = _calculateur.Calculer(demande);

        Assert.Equal(TypeRemise.Groupe, resultat.TypeRemise);
        Assert.Equal(90000, resultat.TotalFcfa);
    }

    [Fact]
    public void La_remise_ne_s_applique_pas_aux_supplements_de_bagages()
    {
        var passagers = Adultes(9).Append(Passager(CategoriePassager.Adulte, 25)).ToArray();

        var resultat = _calculateur.Calculer(Demande(10000, passagers));

        // Billets : 100 000, remise de 10 % : 10 000, supplément : 5 000
        Assert.Equal(95000, resultat.TotalFcfa);
    }

    [Fact]
    public void Sans_passager_le_calcul_est_refuse()
    {
        Assert.Throws<ArgumentException>(() => _calculateur.Calculer(Demande(60000)));
    }
}