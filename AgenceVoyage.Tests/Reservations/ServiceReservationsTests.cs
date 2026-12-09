using AgenceVoyage.Shared;
using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Server.Reservations.Simulations;
using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Enums;
using Xunit;

namespace AgenceVoyage.Tests.Reservations;

public class ServiceReservationsTests
{
    // 15 décembre 2026, 08h00, bus classique, tarif adulte de 5 000 FCFA (simulation du module B)
    private const int DepartId = 2026121501;

    private class HorlogeFixe : IHorloge
    {
        public DateTime Maintenant { get; set; }
    }

    private class ContexteFactice : IContexteUtilisateur
    {
        public int? ClientId { get; set; } = 1;
    }

    private class PaiementFactice : IPaiementService
    {
        public bool Accepter { get; set; } = true;
        public List<DemandePaiementDto> Demandes { get; } = new();

        public Task<ResultatDemandePaiementDto> DemanderPaiementAsync(DemandePaiementDto demande)
        {
            Demandes.Add(demande);
            return Task.FromResult(new ResultatDemandePaiementDto
            {
                Acceptee = Accepter,
                Message = Accepter ? "OK" : "Service indisponible"
            });
        }
    }

    private readonly HorlogeFixe _horloge = new() { Maintenant = new DateTime(2026, 12, 1, 10, 0, 0) };
    private readonly ContexteFactice _contexte = new();
    private readonly PaiementFactice _paiement = new();
    private readonly StockageReservationsMemoire _stockageReservations = new();
    private readonly ServiceSieges _sieges;
    private readonly ServiceReservations _service;

    public ServiceReservationsTests()
    {
        var departs = new DepartServiceSimule();
        _sieges = new ServiceSieges(departs, new StockageBlocagesMemoire(), _horloge);
        _service = new ServiceReservations(departs, new PromotionServiceSimule(), _contexte,
            _paiement, _sieges, _stockageReservations, _horloge);
    }

    private static PassagerDemandeDto Adulte(int? siege, decimal poidsSouteKg = 0) => new()
    {
        Nom = "MENDENG",
        Prenom = "Jean",
        Age = 30,
        SiegeId = siege,
        BagageSoute = poidsSouteKg > 0,
        PoidsSouteKg = poidsSouteKg
    };

    private static PassagerDemandeDto Enfant(int? siege) => new()
    {
        Nom = "MENDENG",
        Prenom = "Lea",
        Age = 8,
        SiegeId = siege
    };

    private static PassagerDemandeDto Bebe(int? siege = null) => new()
    {
        Nom = "MENDENG",
        Prenom = "Paul",
        Age = 1,
        SiegeId = siege
    };

    private static CreerReservationDto Demande(int departId, params PassagerDemandeDto[] passagers) => new()
    {
        DepartId = departId,
        Passagers = passagers.ToList()
    };

    private async Task<EtatSiege> EtatDuSiege(int numero)
    {
        var plan = await _sieges.ObtenirPlanAsync(DepartId);
        return plan.Single(s => s.Numero == numero).Etat;
    }

    [Fact]
    public async Task Une_reservation_valide_est_creee_en_attente_de_paiement()
    {
        var resultat = await _service.CreerAsync(Demande(DepartId, Adulte(5)));

        Assert.True(resultat.Succes);
        var reservation = resultat.Reservation!;
        Assert.Equal(StatutReservation.EnAttente, reservation.Statut);
        Assert.Equal(5000, reservation.MontantTotalFcfa);
        Assert.Equal(_horloge.Maintenant.AddMinutes(30), reservation.ExpireLe);

        var demandePaiement = Assert.Single(_paiement.Demandes);
        Assert.Equal(reservation.Id, demandePaiement.ReservationId);
        Assert.Equal(5000, demandePaiement.MontantFcfa);

        Assert.Equal(EtatSiege.Bloque, await EtatDuSiege(5));
    }

    [Fact]
    public async Task Le_prix_tient_compte_des_categories_et_des_bagages()
    {
        // Adulte (5 000) + 25 kg en soute (5 000 de supplément) + enfant (2 500) + bébé (gratuit)
        var resultat = await _service.CreerAsync(Demande(DepartId, Adulte(1, 25), Enfant(2), Bebe()));

        Assert.True(resultat.Succes);
        var reservation = resultat.Reservation!;
        Assert.Equal(7500, reservation.MontantBilletsFcfa);
        Assert.Equal(5000, reservation.MontantSupplementsFcfa);
        Assert.Equal(12500, reservation.MontantTotalFcfa);
        Assert.Equal(3, reservation.Passagers.Count);
    }

    [Fact]
    public async Task Sans_client_connecte_la_reservation_est_refusee()
    {
        _contexte.ClientId = null;

        var resultat = await _service.CreerAsync(Demande(DepartId, Adulte(5)));

        Assert.False(resultat.Succes);
        Assert.Empty(_paiement.Demandes);
    }

    [Fact]
    public async Task Un_enfant_seul_est_refuse()
    {
        var resultat = await _service.CreerAsync(Demande(DepartId, Enfant(5)));

        Assert.False(resultat.Succes);
        Assert.Empty(_paiement.Demandes);
        Assert.Equal(EtatSiege.Libre, await EtatDuSiege(5));
    }

    [Fact]
    public async Task Un_passager_sans_siege_est_refuse()
    {
        var resultat = await _service.CreerAsync(Demande(DepartId, Adulte(null)));

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Un_bebe_avec_un_siege_est_refuse()
    {
        var resultat = await _service.CreerAsync(Demande(DepartId, Adulte(1), Bebe(2)));

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Deux_passagers_ne_peuvent_pas_avoir_le_meme_siege()
    {
        var resultat = await _service.CreerAsync(Demande(DepartId, Adulte(5), Adulte(5)));

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Un_bagage_de_plus_de_30_kg_est_refuse()
    {
        var resultat = await _service.CreerAsync(Demande(DepartId, Adulte(5, 31)));

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Un_code_promo_invalide_est_refuse()
    {
        var demande = Demande(DepartId, Adulte(5));
        demande.CodePromo = "FAUXCODE";

        var resultat = await _service.CreerAsync(demande);

        Assert.False(resultat.Succes);
        Assert.Equal(EtatSiege.Libre, await EtatDuSiege(5));
    }

    [Fact]
    public async Task Un_code_promo_valide_reduit_le_prix()
    {
        var demande = Demande(DepartId, Adulte(1), Adulte(2));
        demande.CodePromo = "horizon20";

        var resultat = await _service.CreerAsync(demande);

        Assert.True(resultat.Succes);
        var reservation = resultat.Reservation!;
        Assert.Equal(TypeRemise.CodePromo, reservation.TypeRemise);
        Assert.Equal("HORIZON20", reservation.CodePromo);
        Assert.Equal(10000, reservation.MontantBilletsFcfa);
        Assert.Equal(2000, reservation.MontantRemiseFcfa);
        Assert.Equal(8000, reservation.MontantTotalFcfa);
    }

    [Fact]
    public async Task Un_depart_inconnu_est_refuse()
    {
        var resultat = await _service.CreerAsync(Demande(1, Adulte(5)));

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Un_siege_deja_bloque_par_un_autre_client_est_refuse()
    {
        await _sieges.BloquerAsync(DepartId, 2, new[] { 5 });

        var resultat = await _service.CreerAsync(Demande(DepartId, Adulte(5)));

        Assert.False(resultat.Succes);
        Assert.Empty(_paiement.Demandes);
        Assert.Empty(await _service.ListerMesReservationsAsync());
    }

    [Fact]
    public async Task Si_le_paiement_est_refuse_les_sieges_sont_liberes_et_la_reservation_annulee()
    {
        _paiement.Accepter = false;

        var resultat = await _service.CreerAsync(Demande(DepartId, Adulte(5)));

        Assert.False(resultat.Succes);
        Assert.Equal(EtatSiege.Libre, await EtatDuSiege(5));

        var stockee = await _stockageReservations.ObtenirAsync(1);
        Assert.Equal(StatutReservation.Annulee, stockee!.Statut);
    }

    [Fact]
    public async Task La_confirmation_du_paiement_confirme_la_reservation_et_occupe_les_sieges()
    {
        var creation = await _service.CreerAsync(Demande(DepartId, Adulte(5)));

        var confirmation = await _service.ConfirmerPaiementAsync(creation.Reservation!.Id);

        Assert.True(confirmation.Succes);
        var reservation = await _service.ObtenirAsync(creation.Reservation.Id);
        Assert.Equal(StatutReservation.Confirmee, reservation!.Statut);
        Assert.Equal(EtatSiege.Occupe, await EtatDuSiege(5));
    }

    [Fact]
    public async Task La_confirmation_apres_30_minutes_fait_expirer_la_reservation()
    {
        var creation = await _service.CreerAsync(Demande(DepartId, Adulte(5)));
        _horloge.Maintenant = _horloge.Maintenant.AddMinutes(31);

        var confirmation = await _service.ConfirmerPaiementAsync(creation.Reservation!.Id);

        Assert.False(confirmation.Succes);
        var stockee = await _stockageReservations.ObtenirAsync(creation.Reservation.Id);
        Assert.Equal(StatutReservation.Expiree, stockee!.Statut);
        Assert.Equal(EtatSiege.Libre, await EtatDuSiege(5));
    }

    [Fact]
    public async Task Une_confirmation_envoyee_deux_fois_ne_pose_pas_de_probleme()
    {
        var creation = await _service.CreerAsync(Demande(DepartId, Adulte(5)));
        int id = creation.Reservation!.Id;

        var premiere = await _service.ConfirmerPaiementAsync(id);
        var seconde = await _service.ConfirmerPaiementAsync(id);

        Assert.True(premiere.Succes);
        Assert.True(seconde.Succes);
    }

    [Fact]
    public async Task Les_reservations_non_payees_expirent_et_liberent_leurs_sieges()
    {
        var creation = await _service.CreerAsync(Demande(DepartId, Adulte(5)));
        _horloge.Maintenant = _horloge.Maintenant.AddMinutes(31);

        int expirees = await _service.ExpirerReservationsAsync();

        Assert.Equal(1, expirees);
        var stockee = await _stockageReservations.ObtenirAsync(creation.Reservation!.Id);
        Assert.Equal(StatutReservation.Expiree, stockee!.Statut);

        // Un autre client peut maintenant prendre le siège
        var blocage = await _sieges.BloquerAsync(DepartId, 2, new[] { 5 });
        Assert.True(blocage.Succes);
    }

    [Fact]
    public async Task Un_client_ne_voit_pas_la_reservation_d_un_autre_client()
    {
        var creation = await _service.CreerAsync(Demande(DepartId, Adulte(5)));

        _contexte.ClientId = 2;
        var vue = await _service.ObtenirAsync(creation.Reservation!.Id);

        Assert.Null(vue);
    }

    [Fact]
    public async Task Mes_reservations_sont_listees_de_la_plus_recente_a_la_plus_ancienne()
    {
        var premiere = await _service.CreerAsync(Demande(DepartId, Adulte(1)));
        var seconde = await _service.CreerAsync(Demande(DepartId, Adulte(2)));

        var liste = await _service.ListerMesReservationsAsync();

        Assert.Equal(2, liste.Count);
        Assert.Equal(seconde.Reservation!.Id, liste[0].Id);
        Assert.Equal(premiere.Reservation!.Id, liste[1].Id);
    }
}