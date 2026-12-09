using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Server.Reservations.Simulations;
using AgenceVoyage.Shared.Reservations.Dtos;
using Xunit;

namespace AgenceVoyage.Tests.Reservations;

public class ServicePassagersFrequentsTests
{
    private readonly HorlogeFixe _horloge = new() { Maintenant = new DateTime(2026, 12, 1, 10, 0, 0) };
    private readonly ContexteFactice _contexte = new();
    private readonly ServicePassagersFrequents _service;

    public ServicePassagersFrequentsTests()
    {
        _service = new ServicePassagersFrequents(new StockagePassagersFrequentsMemoire(), _contexte, _horloge);
    }

    private static AjouterPassagerFrequentDto Passager(string nom = "MENDENG", string prenom = "Jean", int age = 30) => new()
    {
        Nom = nom,
        Prenom = prenom,
        Age = age
    };

    [Fact]
    public async Task Un_passager_enregistre_apparait_dans_la_liste()
    {
        var resultat = await _service.AjouterAsync(Passager());

        Assert.True(resultat.Succes);
        var passager = Assert.Single(await _service.ListerAsync());
        Assert.Equal("MENDENG", passager.Nom);
        Assert.Equal("Jean", passager.Prenom);
        Assert.Equal(30, passager.Age);
    }

    [Fact]
    public async Task L_age_est_recalcule_avec_le_temps()
    {
        await _service.AjouterAsync(Passager(age: 30));

        _horloge.Maintenant = new DateTime(2027, 3, 1);
        var passager = Assert.Single(await _service.ListerAsync());

        Assert.Equal(31, passager.Age);
    }

    [Theory]
    [InlineData("", "Jean")]
    [InlineData("MENDENG", "  ")]
    public async Task Le_nom_et_le_prenom_sont_obligatoires(string nom, string prenom)
    {
        var resultat = await _service.AjouterAsync(Passager(nom, prenom));

        Assert.False(resultat.Succes);
        Assert.Empty(await _service.ListerAsync());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(121)]
    public async Task Un_age_invalide_est_refuse(int age)
    {
        var resultat = await _service.AjouterAsync(Passager(age: age));

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Un_passager_deja_enregistre_est_refuse_meme_avec_une_casse_differente()
    {
        await _service.AjouterAsync(Passager("MENDENG", "Jean"));

        var resultat = await _service.AjouterAsync(Passager("mendeng", "JEAN"));

        Assert.False(resultat.Succes);
        Assert.Single(await _service.ListerAsync());
    }

    [Fact]
    public async Task Un_passager_peut_etre_supprime()
    {
        await _service.AjouterAsync(Passager());
        int id = (await _service.ListerAsync())[0].Id;

        var resultat = await _service.SupprimerAsync(id);

        Assert.True(resultat.Succes);
        Assert.Empty(await _service.ListerAsync());
    }

    [Fact]
    public async Task Un_client_ne_peut_pas_supprimer_le_passager_d_un_autre()
    {
        await _service.AjouterAsync(Passager());
        int id = (await _service.ListerAsync())[0].Id;

        _contexte.ClientId = 2;
        var resultat = await _service.SupprimerAsync(id);

        Assert.False(resultat.Succes);

        _contexte.ClientId = 1;
        Assert.Single(await _service.ListerAsync());
    }

    [Fact]
    public async Task Chaque_client_ne_voit_que_ses_passagers()
    {
        await _service.AjouterAsync(Passager());

        _contexte.ClientId = 2;

        Assert.Empty(await _service.ListerAsync());
    }
}
