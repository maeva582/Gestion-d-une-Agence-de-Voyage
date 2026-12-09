using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Server.Reservations.Simulations;
using AgenceVoyage.Shared.Reservations.Dtos;
using Xunit;

namespace AgenceVoyage.Tests.Reservations;

public class ServiceAvisTests
{
    // Premier et deuxième départs du 15 décembre 2026 : 08h00 et 14h00, bus classique
    private const int DepartMatin = 2026121501;
    private const int DepartApresMidi = 2026121502;

    private readonly HorlogeFixe _horloge = new() { Maintenant = new DateTime(2026, 12, 1, 10, 0, 0) };
    private readonly ContexteFactice _contexte = new();
    private readonly ServiceReservations _reservations;
    private readonly ServiceAvis _service;

    public ServiceAvisTests()
    {
        var departs = new DepartServiceSimule();
        var sieges = new ServiceSieges(departs, new StockageBlocagesMemoire(), _horloge);
        _reservations = new ServiceReservations(departs, new PromotionServiceSimule(), _contexte,
            new PaiementFactice(), sieges, new StockageReservationsMemoire(), _horloge);
        _service = new ServiceAvis(_reservations, new StockageAvisMemoire(), _contexte, _horloge);
    }

    private async Task<int> CreerAsync(int departId, int siege = 5)
    {
        var creation = await _reservations.CreerAsync(new CreerReservationDto
        {
            DepartId = departId,
            Passagers = new List<PassagerDemandeDto>
            {
                new() { Nom = "MENDENG", Prenom = "Jean", Age = 30, SiegeId = siege }
            }
        });

        Assert.True(creation.Succes);
        return creation.Reservation!.Id;
    }

    private async Task<int> CreerEtConfirmerAsync(int departId, int siege = 5)
    {
        int id = await CreerAsync(departId, siege);
        Assert.True((await _reservations.ConfirmerPaiementAsync(id)).Succes);
        return id;
    }

    private static DeposerAvisDto Avis(int reservationId, int note = 4, string? commentaire = "Très bon voyage") => new()
    {
        ReservationId = reservationId,
        Note = note,
        Commentaire = commentaire
    };

    private void ApresLeVoyageDuMatin() =>
        _horloge.Maintenant = new DateTime(2026, 12, 15, 12, 0, 0);

    [Fact]
    public async Task Un_avis_avant_le_voyage_est_refuse()
    {
        int id = await CreerEtConfirmerAsync(DepartMatin);

        var resultat = await _service.DeposerAsync(Avis(id));

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Un_avis_apres_le_voyage_est_enregistre()
    {
        int id = await CreerEtConfirmerAsync(DepartMatin);
        ApresLeVoyageDuMatin();

        var resultat = await _service.DeposerAsync(Avis(id, note: 4));

        Assert.True(resultat.Succes);
        var avis = Assert.Single(await _service.ListerMesAvisAsync());
        Assert.Equal(4, avis.Note);
        Assert.Equal("Yaoundé → Douala", avis.Trajet);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task La_note_doit_etre_entre_1_et_5(int note)
    {
        int id = await CreerEtConfirmerAsync(DepartMatin);
        ApresLeVoyageDuMatin();

        var resultat = await _service.DeposerAsync(Avis(id, note));

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Un_commentaire_de_plus_de_500_caracteres_est_refuse()
    {
        int id = await CreerEtConfirmerAsync(DepartMatin);
        ApresLeVoyageDuMatin();

        var resultat = await _service.DeposerAsync(Avis(id, commentaire: new string('a', 501)));

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Un_seul_avis_par_voyage()
    {
        int id = await CreerEtConfirmerAsync(DepartMatin);
        ApresLeVoyageDuMatin();

        var premier = await _service.DeposerAsync(Avis(id));
        var second = await _service.DeposerAsync(Avis(id, note: 1));

        Assert.True(premier.Succes);
        Assert.False(second.Succes);
        Assert.Single(await _service.ListerMesAvisAsync());
    }

    [Fact]
    public async Task Une_reservation_non_payee_ne_peut_pas_etre_notee()
    {
        int id = await CreerAsync(DepartMatin);
        ApresLeVoyageDuMatin();

        var resultat = await _service.DeposerAsync(Avis(id));

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Un_client_ne_peut_pas_noter_le_voyage_d_un_autre()
    {
        int id = await CreerEtConfirmerAsync(DepartMatin);
        ApresLeVoyageDuMatin();
        _contexte.ClientId = 2;

        var resultat = await _service.DeposerAsync(Avis(id));

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task L_historique_ne_contient_que_les_voyages_confirmes_deja_effectues()
    {
        int matin = await CreerEtConfirmerAsync(DepartMatin);
        await CreerEtConfirmerAsync(DepartApresMidi, siege: 6);
        _horloge.Maintenant = new DateTime(2026, 12, 15, 10, 0, 0); // matin parti, après-midi pas encore

        var historique = await _service.ListerHistoriqueAsync();

        var voyage = Assert.Single(historique);
        Assert.Equal(matin, voyage.Reservation.Id);
        Assert.False(voyage.AvisDepose);
        Assert.Null(voyage.Note);
    }

    [Fact]
    public async Task L_historique_indique_la_note_donnee()
    {
        int id = await CreerEtConfirmerAsync(DepartMatin);
        ApresLeVoyageDuMatin();
        await _service.DeposerAsync(Avis(id, note: 5));

        var voyage = Assert.Single(await _service.ListerHistoriqueAsync());

        Assert.True(voyage.AvisDepose);
        Assert.Equal(5, voyage.Note);
    }

    [Fact]
    public async Task L_historique_ne_contient_pas_les_reservations_annulees()
    {
        int id = await CreerEtConfirmerAsync(DepartMatin);
        await _reservations.AnnulerAsync(id);
        ApresLeVoyageDuMatin();

        var historique = await _service.ListerHistoriqueAsync();

        Assert.Empty(historique);
    }
}
