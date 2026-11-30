using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Server.Reservations.Simulations;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Enums;
using Xunit;

namespace AgenceVoyage.Tests.Reservations;

public class ServiceSiegesTests
{
    // 15 décembre 2026, premier départ de la simulation : 08h00, bus classique de 70 places
    private const int DepartId = 2026121501;

    private class HorlogeFixe : IHorloge
    {
        public DateTime Maintenant { get; set; }
    }

    private readonly HorlogeFixe _horloge = new() { Maintenant = new DateTime(2026, 12, 1, 10, 0, 0) };
    private readonly StockageBlocagesMemoire _stockage = new();
    private readonly ServiceSieges _service;

    public ServiceSiegesTests()
    {
        _service = new ServiceSieges(new DepartServiceSimule(), _stockage, _horloge);
    }

    // Dans la simulation, l'identifiant d'un siège est son numéro
    private async Task<SiegeEtatDto> Siege(int numero, int? clientId = null)
    {
        var plan = await _service.ObtenirPlanAsync(DepartId, clientId);
        return plan.Single(s => s.Numero == numero);
    }

    [Fact]
    public async Task Au_depart_tous_les_sieges_sont_libres()
    {
        var plan = await _service.ObtenirPlanAsync(DepartId);

        Assert.Equal(70, plan.Count);
        Assert.All(plan, s => Assert.Equal(EtatSiege.Libre, s.Etat));
    }

    [Fact]
    public async Task Un_siege_bloque_apparait_bloque_pour_les_autres_clients()
    {
        await _service.BloquerAsync(DepartId, 1, new[] { 5 });

        var vuParAutre = await Siege(5, clientId: 2);
        var vuParProprietaire = await Siege(5, clientId: 1);

        Assert.Equal(EtatSiege.Bloque, vuParAutre.Etat);
        Assert.False(vuParAutre.BloqueParLeClient);
        Assert.Equal(EtatSiege.Bloque, vuParProprietaire.Etat);
        Assert.True(vuParProprietaire.BloqueParLeClient);
    }

    [Fact]
    public async Task Plusieurs_sieges_peuvent_etre_bloques_pour_30_minutes()
    {
        var resultat = await _service.BloquerAsync(DepartId, 1, new[] { 3, 4, 5 });

        DateTime? attendu = _horloge.Maintenant.AddMinutes(30);
        Assert.True(resultat.Succes);
        Assert.Equal(3, resultat.SiegesBloques.Count);
        Assert.Equal(attendu, resultat.ExpireLe);
    }

    [Fact]
    public async Task Un_siege_bloque_par_un_autre_client_est_refuse()
    {
        await _service.BloquerAsync(DepartId, 1, new[] { 5 });

        var resultat = await _service.BloquerAsync(DepartId, 2, new[] { 5 });

        Assert.False(resultat.Succes);
        Assert.Contains(5, resultat.SiegesRefuses);
    }

    [Fact]
    public async Task Le_blocage_est_tout_ou_rien()
    {
        await _service.BloquerAsync(DepartId, 1, new[] { 5 });

        var resultat = await _service.BloquerAsync(DepartId, 2, new[] { 4, 5 });

        Assert.False(resultat.Succes);
        Assert.Equal(EtatSiege.Libre, (await Siege(4)).Etat);
    }

    [Fact]
    public async Task Un_client_peut_reprendre_ses_propres_sieges_et_prolonger_le_delai()
    {
        await _service.BloquerAsync(DepartId, 1, new[] { 5 });
        _horloge.Maintenant = _horloge.Maintenant.AddMinutes(10);

        var resultat = await _service.BloquerAsync(DepartId, 1, new[] { 5 });

        DateTime? attendu = _horloge.Maintenant.AddMinutes(30);
        Assert.True(resultat.Succes);
        Assert.Equal(attendu, resultat.ExpireLe);
    }

    [Fact]
    public async Task Sans_paiement_le_siege_est_libere_apres_30_minutes()
    {
        await _service.BloquerAsync(DepartId, 1, new[] { 5 });

        _horloge.Maintenant = _horloge.Maintenant.AddMinutes(29);
        Assert.Equal(EtatSiege.Bloque, (await Siege(5)).Etat);

        _horloge.Maintenant = _horloge.Maintenant.AddMinutes(1);
        Assert.Equal(EtatSiege.Libre, (await Siege(5)).Etat);

        // Un autre client peut maintenant le prendre
        var resultat = await _service.BloquerAsync(DepartId, 2, new[] { 5 });
        Assert.True(resultat.Succes);
    }

    [Fact]
    public async Task Un_siege_confirme_est_occupe_et_ne_peut_plus_etre_bloque()
    {
        await _service.BloquerAsync(DepartId, 1, new[] { 5 });

        bool confirme = await _service.ConfirmerAsync(DepartId, 1, new[] { 5 });
        var resultat = await _service.BloquerAsync(DepartId, 2, new[] { 5 });

        Assert.True(confirme);
        Assert.Equal(EtatSiege.Occupe, (await Siege(5)).Etat);
        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Un_siege_occupe_reste_occupe_meme_apres_30_minutes()
    {
        await _service.BloquerAsync(DepartId, 1, new[] { 5 });
        await _service.ConfirmerAsync(DepartId, 1, new[] { 5 });

        _horloge.Maintenant = _horloge.Maintenant.AddHours(2);

        Assert.Equal(EtatSiege.Occupe, (await Siege(5)).Etat);
    }

    [Fact]
    public async Task La_confirmation_apres_expiration_echoue()
    {
        await _service.BloquerAsync(DepartId, 1, new[] { 5 });
        _horloge.Maintenant = _horloge.Maintenant.AddMinutes(31);

        bool confirme = await _service.ConfirmerAsync(DepartId, 1, new[] { 5 });

        Assert.False(confirme);
        Assert.Equal(EtatSiege.Libre, (await Siege(5)).Etat);
    }

    [Fact]
    public async Task Liberer_un_siege_le_rend_libre()
    {
        await _service.BloquerAsync(DepartId, 1, new[] { 5 });

        await _service.LibererAsync(DepartId, 1, new[] { 5 });

        Assert.Equal(EtatSiege.Libre, (await Siege(5)).Etat);
    }

    [Fact]
    public async Task Un_siege_inexistant_est_refuse()
    {
        var resultat = await _service.BloquerAsync(DepartId, 1, new[] { 9999 });

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Sans_siege_selectionne_le_blocage_est_refuse()
    {
        var resultat = await _service.BloquerAsync(DepartId, 1, new List<int>());

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Un_depart_inconnu_est_refuse()
    {
        var resultat = await _service.BloquerAsync(1, 1, new[] { 5 });

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Un_depart_deja_parti_est_refuse()
    {
        _horloge.Maintenant = new DateTime(2026, 12, 15, 9, 0, 0);

        var resultat = await _service.BloquerAsync(DepartId, 1, new[] { 5 });

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task La_purge_supprime_les_blocages_expires_mais_garde_les_sieges_confirmes()
    {
        await _service.BloquerAsync(DepartId, 1, new[] { 1, 2, 3 });
        await _service.ConfirmerAsync(DepartId, 1, new[] { 3 });
        _horloge.Maintenant = _horloge.Maintenant.AddMinutes(31);

        int supprimes = await _service.PurgerExpiresAsync();

        Assert.Equal(2, supprimes);
        Assert.Equal(EtatSiege.Occupe, (await Siege(3)).Etat);
        Assert.Equal(EtatSiege.Libre, (await Siege(1)).Etat);
    }

    [Fact]
    public async Task Cinquante_clients_simultanes_ne_peuvent_pas_bloquer_le_meme_siege()
    {
        var tentatives = Enumerable.Range(1, 50)
            .Select(client => Task.Run(() => _service.BloquerAsync(DepartId, client, new[] { 7 })));

        var resultats = await Task.WhenAll(tentatives);

        Assert.Equal(1, resultats.Count(r => r.Succes));
        Assert.Equal(EtatSiege.Bloque, (await Siege(7)).Etat);
    }
}