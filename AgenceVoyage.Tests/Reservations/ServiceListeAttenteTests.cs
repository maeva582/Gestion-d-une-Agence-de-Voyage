using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Server.Reservations.Simulations;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Enums;
using Xunit;

namespace AgenceVoyage.Tests.Reservations;

public class ServiceListeAttenteTests
{
    // 15 décembre 2026, 08h00, bus classique de 70 places
    private const int DepartId = 2026121501;
    private const int NombreSieges = 70;

    private readonly HorlogeFixe _horloge = new() { Maintenant = new DateTime(2026, 12, 1, 10, 0, 0) };
    private readonly ContexteFactice _contexte = new();
    private readonly NotificationServiceSimule _notifications = new();
    private readonly StockageReservationsMemoire _stockageReservations = new();
    private readonly ServiceSieges _sieges;
    private readonly ServiceListeAttente _service;
    private readonly ServiceReservations _reservations;

    public ServiceListeAttenteTests()
    {
        var departs = new DepartServiceSimule();
        _sieges = new ServiceSieges(departs, new StockageBlocagesMemoire(), _horloge);
        _service = new ServiceListeAttente(departs, _sieges, _contexte,
            new StockageListeAttenteMemoire(), _notifications, _horloge);
        _reservations = new ServiceReservations(departs, new PromotionServiceSimule(), _contexte,
            new PaiementFactice(), _sieges, _stockageReservations, _horloge, listeAttente: _service);
    }

    /// <summary>Un autre client bloque tous les sièges : le départ est complet.</summary>
    private async Task RemplirLeBusAsync()
    {
        var resultat = await _sieges.BloquerAsync(DepartId, 99, Enumerable.Range(1, NombreSieges));
        Assert.True(resultat.Succes);
    }

    private static InscriptionListeAttenteDto Demande(int places = 1) => new()
    {
        DepartId = DepartId,
        NombrePlaces = places
    };

    [Fact]
    public async Task Inscription_refusee_tant_qu_il_reste_des_places()
    {
        var resultat = await _service.InscrireAsync(Demande());

        Assert.False(resultat.Succes);
        Assert.Empty(await _service.ListerMesInscriptionsAsync());
    }

    [Fact]
    public async Task Inscription_acceptee_quand_le_depart_est_complet()
    {
        await RemplirLeBusAsync();

        var resultat = await _service.InscrireAsync(Demande(2));

        Assert.True(resultat.Succes);
        var inscription = Assert.Single(await _service.ListerMesInscriptionsAsync());
        Assert.Equal(StatutListeAttente.EnAttente, inscription.Statut);
        Assert.Equal(2, inscription.NombrePlaces);
        Assert.Equal("Yaoundé", inscription.VilleDepart);
    }

    [Fact]
    public async Task On_ne_peut_pas_s_inscrire_deux_fois_au_meme_depart()
    {
        await RemplirLeBusAsync();
        await _service.InscrireAsync(Demande());

        var seconde = await _service.InscrireAsync(Demande());

        Assert.False(seconde.Succes);
        Assert.Single(await _service.ListerMesInscriptionsAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task Le_nombre_de_places_doit_etre_entre_1_et_20(int places)
    {
        await RemplirLeBusAsync();

        var resultat = await _service.InscrireAsync(Demande(places));

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Un_depart_inconnu_est_refuse()
    {
        var resultat = await _service.InscrireAsync(new InscriptionListeAttenteDto { DepartId = 1, NombrePlaces = 1 });

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Quitter_la_liste_d_attente_retire_l_inscription()
    {
        await RemplirLeBusAsync();
        await _service.InscrireAsync(Demande());
        var inscription = (await _service.ListerMesInscriptionsAsync())[0];

        var resultat = await _service.QuitterAsync(inscription.Id);

        Assert.True(resultat.Succes);
        Assert.Empty(await _service.ListerMesInscriptionsAsync());
    }

    [Fact]
    public async Task Un_client_ne_peut_pas_retirer_l_inscription_d_un_autre()
    {
        await RemplirLeBusAsync();
        await _service.InscrireAsync(Demande());
        var inscription = (await _service.ListerMesInscriptionsAsync())[0];

        _contexte.ClientId = 2;
        var resultat = await _service.QuitterAsync(inscription.Id);

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Une_place_liberee_previent_le_client_en_attente()
    {
        await RemplirLeBusAsync();
        await _service.InscrireAsync(Demande());

        await _sieges.LibererAsync(DepartId, 99, new[] { 10 });
        int prevenus = await _service.NotifierSiPlacesAsync(DepartId);

        Assert.Equal(1, prevenus);
        var notification = Assert.Single(_notifications.Envoyees);
        Assert.Equal(1, notification.ClientId);
        Assert.Equal("PlaceDisponible", notification.Type);

        var inscription = (await _service.ListerMesInscriptionsAsync())[0];
        Assert.Equal(StatutListeAttente.Notifie, inscription.Statut);
    }

    [Fact]
    public async Task Personne_n_est_prevenu_tant_que_le_depart_reste_complet()
    {
        await RemplirLeBusAsync();
        await _service.InscrireAsync(Demande());

        int prevenus = await _service.NotifierSiPlacesAsync(DepartId);

        Assert.Equal(0, prevenus);
        Assert.Empty(_notifications.Envoyees);
    }

    [Fact]
    public async Task Une_seule_place_liberee_ne_previent_que_le_premier_inscrit()
    {
        await RemplirLeBusAsync();

        _contexte.ClientId = 1;
        await _service.InscrireAsync(Demande());
        _horloge.Maintenant = _horloge.Maintenant.AddMinutes(1);
        _contexte.ClientId = 3;
        await _service.InscrireAsync(Demande());

        await _sieges.LibererAsync(DepartId, 99, new[] { 10 });
        int prevenus = await _service.NotifierSiPlacesAsync(DepartId);

        Assert.Equal(1, prevenus);
        Assert.Equal(1, Assert.Single(_notifications.Envoyees).ClientId);
    }

    [Fact]
    public async Task Une_annulation_previent_automatiquement_la_liste_d_attente()
    {
        // Le client 2 réserve et paie le siège 5, puis un autre client bloque tout le reste
        _contexte.ClientId = 2;
        var creation = await _reservations.CreerAsync(new CreerReservationDto
        {
            DepartId = DepartId,
            Passagers = new List<PassagerDemandeDto>
            {
                new() { Nom = "TCHOUA", Prenom = "Paul", Age = 40, SiegeId = 5 }
            }
        });
        Assert.True(creation.Succes);
        await _reservations.ConfirmerPaiementAsync(creation.Reservation!.Id);

        var autres = Enumerable.Range(1, NombreSieges).Where(s => s != 5).ToList();
        await _sieges.BloquerAsync(DepartId, 99, autres);

        // Le client 1 s'inscrit sur la liste d'attente
        _contexte.ClientId = 1;
        Assert.True((await _service.InscrireAsync(Demande())).Succes);

        // Le client 2 annule : le client 1 doit être prévenu
        _contexte.ClientId = 2;
        var annulation = await _reservations.AnnulerAsync(creation.Reservation.Id);

        Assert.True(annulation.Succes);
        Assert.Equal(1, Assert.Single(_notifications.Envoyees).ClientId);
    }
}
