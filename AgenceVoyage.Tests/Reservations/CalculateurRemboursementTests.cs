using AgenceVoyage.Server.Reservations.Services;
using Xunit;

namespace AgenceVoyage.Tests.Reservations;

public class CalculateurRemboursementTests
{
    private readonly CalculateurRemboursement _calculateur = new();
    private static readonly DateTime Depart = new(2026, 12, 15, 8, 0, 0);

    [Theory]
    [InlineData(100.0, 80)]
    [InlineData(48.5, 80)]
    [InlineData(48.0, 50)]
    [InlineData(30.0, 50)]
    [InlineData(12.0, 50)]
    [InlineData(11.9, 0)]
    [InlineData(1.0, 0)]
    public void Le_pourcentage_remboursable_depend_du_delai_avant_le_depart(double heuresAvant, int pourcentageAttendu)
    {
        var maintenant = Depart.AddHours(-heuresAvant);

        var apercu = _calculateur.Calculer(Depart, maintenant, 10000);

        Assert.True(apercu.AnnulationPossible);
        Assert.Equal(pourcentageAttendu, apercu.PourcentageRemboursement);
    }

    [Theory]
    [InlineData(100.0, 8000)]
    [InlineData(24.0, 5000)]
    [InlineData(5.0, 0)]
    public void Le_montant_remboursable_est_calcule_sur_le_montant_paye(double heuresAvant, int montantAttendu)
    {
        var apercu = _calculateur.Calculer(Depart, Depart.AddHours(-heuresAvant), 10000);

        Assert.Equal(10000, apercu.MontantPayeFcfa);
        Assert.Equal(montantAttendu, apercu.MontantRemboursableFcfa);
    }

    [Fact]
    public void Le_montant_est_arrondi_au_franc_superieur_a_la_moitie()
    {
        // 50 % de 12 345 = 6 172,5 : arrondi à 6 173
        var apercu = _calculateur.Calculer(Depart, Depart.AddHours(-24), 12345);

        Assert.Equal(6173, apercu.MontantRemboursableFcfa);
    }

    [Fact]
    public void Apres_le_depart_l_annulation_est_impossible()
    {
        var apercu = _calculateur.Calculer(Depart, Depart.AddMinutes(1), 10000);

        Assert.False(apercu.AnnulationPossible);
        Assert.Equal(0, apercu.MontantRemboursableFcfa);
    }

    [Fact]
    public void Au_moment_exact_du_depart_l_annulation_est_impossible()
    {
        var apercu = _calculateur.Calculer(Depart, Depart, 10000);

        Assert.False(apercu.AnnulationPossible);
    }
}
