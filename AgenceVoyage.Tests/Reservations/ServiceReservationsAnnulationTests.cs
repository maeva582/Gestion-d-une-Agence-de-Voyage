using AgenceVoyage.Shared;
using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Server.Reservations.Simulations;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Enums;
using Xunit;

namespace AgenceVoyage.Tests.Reservations;

public class ServiceReservationsAnnulationTests
{
    // 15 décembre 2026, 08h00, bus classique, tarif adulte de 5 000 FCFA (simulation du module B)
    private const int DepartId = 2026121501;

    private readonly HorlogeFixe _horloge = new() { Maintenant = new DateTime(2026, 12, 1, 10, 0, 0) };
    private readonly ContexteFactice _contexte = new();
    private readonly PaiementFactice _paiement = new();
    private readonly RemboursementServiceSimule _remboursements = new();
    private readonly StockageReservationsMemoire _stockage = new();
    private readonly ServiceSieges _sieges;
    private readonly ServiceReservations _service;

    public ServiceReservationsAnnulationTests()
    {
        var departs = new DepartServiceSimule();
        _sieges = new ServiceSieges(departs, new StockageBlocagesMemoire(), _horloge);
        _service = new ServiceReservations(departs, new PromotionServiceSimule(), _contexte,
            _paiement, _sieges, _stockage, _horloge, _remboursements);
    }

    private static PassagerDemandeDto Adulte(int? siege) => new()
    {
        Nom = "MENDENG",
        Prenom = "Jean",
        Age = 30,
        SiegeId = siege
    };

    private async Task<int> CreerAsync(params int[] sieges)
    {
        var demande = new CreerReservationDto
        {
            DepartId = DepartId,
            Passagers = sieges.Select(s => Adulte(s)).ToList()
        };

        var creation = await _service.CreerAsync(demande);
        Assert.True(creation.Succes);
        return creation.Reservation!.Id;
    }

    private async Task<int> CreerEtConfirmerAsync(params int[] sieges)
    {
        int id = await CreerAsync(sieges);
        var confirmation = await _service.ConfirmerPaiementAsync(id);
        Assert.True(confirmation.Succes);
        return id;
    }

    private async Task<EtatSiege> EtatDuSiege(int numero)
    {
        var plan = await _sieges.ObtenirPlanAsync(DepartId);
        return plan.Single(s => s.Numero == numero).Etat;
    }

    // ---------------- Annulation ----------------

    [Fact]
    public async Task Annuler_plus_de_48h_avant_le_depart_rembourse_80_pourcent()
    {
        int id = await CreerEtConfirmerAsync(5);

        var resultat = await _service.AnnulerAsync(id);

        Assert.True(resultat.Succes);
        Assert.Equal(80, resultat.PourcentageRemboursement);
        Assert.Equal(4000, resultat.MontantRemboursableFcfa);

        var demande = Assert.Single(_remboursements.DemandesRecues);
        Assert.Equal(id, demande.ReservationId);
        Assert.Equal(4000, demande.MontantRemboursableFcfa);

        Assert.Equal(EtatSiege.Libre, await EtatDuSiege(5));
    }

    [Fact]
    public async Task Annuler_entre_48h_et_12h_avant_le_depart_rembourse_50_pourcent()
    {
        int id = await CreerEtConfirmerAsync(5);
        _horloge.Maintenant = new DateTime(2026, 12, 13, 20, 0, 0); // 36 h avant le départ

        var resultat = await _service.AnnulerAsync(id);

        Assert.True(resultat.Succes);
        Assert.Equal(50, resultat.PourcentageRemboursement);
        Assert.Equal(2500, resultat.MontantRemboursableFcfa);
    }

    [Fact]
    public async Task Annuler_moins_de_12h_avant_le_depart_ne_rembourse_rien()
    {
        int id = await CreerEtConfirmerAsync(5);
        _horloge.Maintenant = new DateTime(2026, 12, 15, 0, 0, 0); // 8 h avant le départ

        var resultat = await _service.AnnulerAsync(id);

        Assert.True(resultat.Succes);
        Assert.Equal(0, resultat.MontantRemboursableFcfa);
        Assert.Empty(_remboursements.DemandesRecues);
        Assert.Equal(EtatSiege.Libre, await EtatDuSiege(5));
    }

    [Fact]
    public async Task Annuler_une_reservation_non_payee_est_gratuit_et_libere_les_sieges()
    {
        int id = await CreerAsync(5);

        var resultat = await _service.AnnulerAsync(id);

        Assert.True(resultat.Succes);
        Assert.Equal(0, resultat.MontantRemboursableFcfa);
        Assert.Empty(_remboursements.DemandesRecues);
        Assert.Equal(EtatSiege.Libre, await EtatDuSiege(5));

        var reservation = await _service.ObtenirAsync(id);
        Assert.Equal(StatutReservation.Annulee, reservation!.Statut);
    }

    [Fact]
    public async Task Annuler_apres_le_depart_est_refuse()
    {
        int id = await CreerEtConfirmerAsync(5);
        _horloge.Maintenant = new DateTime(2026, 12, 15, 9, 0, 0);

        var resultat = await _service.AnnulerAsync(id);

        Assert.False(resultat.Succes);
        Assert.Empty(_remboursements.DemandesRecues);
    }

    [Fact]
    public async Task Annuler_deux_fois_est_refuse_la_seconde_fois()
    {
        int id = await CreerEtConfirmerAsync(5);

        var premiere = await _service.AnnulerAsync(id);
        var seconde = await _service.AnnulerAsync(id);

        Assert.True(premiere.Succes);
        Assert.False(seconde.Succes);
        Assert.Single(_remboursements.DemandesRecues);
    }

    [Fact]
    public async Task Un_client_ne_peut_pas_annuler_la_reservation_d_un_autre()
    {
        int id = await CreerEtConfirmerAsync(5);
        _contexte.ClientId = 2;

        var resultat = await _service.AnnulerAsync(id);

        Assert.False(resultat.Succes);
        Assert.Equal(EtatSiege.Occupe, await EtatDuSiege(5));
    }

    [Fact]
    public async Task Une_reservation_annulee_garde_le_montant_remboursable()
    {
        int id = await CreerEtConfirmerAsync(5);

        await _service.AnnulerAsync(id);
        var reservation = await _service.ObtenirAsync(id);

        Assert.Equal(StatutReservation.Annulee, reservation!.Statut);
        Assert.Equal(80, reservation.PourcentageRemboursement);
        Assert.Equal(4000, reservation.MontantRemboursableFcfa);
        Assert.NotNull(reservation.DateAnnulation);
    }

    [Fact]
    public async Task L_apercu_de_l_annulation_ne_modifie_rien()
    {
        int id = await CreerEtConfirmerAsync(5);

        var apercu = await _service.ApercuAnnulationAsync(id);
        var reservation = await _service.ObtenirAsync(id);

        Assert.True(apercu.AnnulationPossible);
        Assert.Equal(80, apercu.PourcentageRemboursement);
        Assert.Equal(4000, apercu.MontantRemboursableFcfa);
        Assert.Equal(StatutReservation.Confirmee, reservation!.Statut);
        Assert.Empty(_remboursements.DemandesRecues);
    }

    // ---------------- Modification des sièges ----------------

    [Fact]
    public async Task Modifier_les_sieges_libere_les_anciens_et_occupe_les_nouveaux()
    {
        int id = await CreerEtConfirmerAsync(5);

        var resultat = await _service.ModifierSiegesAsync(id, new[] { 8 });

        Assert.True(resultat.Succes);
        Assert.Equal(EtatSiege.Libre, await EtatDuSiege(5));
        Assert.Equal(EtatSiege.Occupe, await EtatDuSiege(8));

        var reservation = await _service.ObtenirAsync(id);
        Assert.Equal(8, reservation!.Passagers[0].SiegeId);
    }

    [Fact]
    public async Task Modifier_vers_un_siege_pris_par_un_autre_client_est_refuse()
    {
        int id = await CreerEtConfirmerAsync(5);
        await _sieges.BloquerAsync(DepartId, 2, new[] { 8 });

        var resultat = await _service.ModifierSiegesAsync(id, new[] { 8 });

        Assert.False(resultat.Succes);
        Assert.Equal(EtatSiege.Occupe, await EtatDuSiege(5));
    }

    [Fact]
    public async Task Modifier_moins_de_12h_avant_le_depart_est_refuse()
    {
        int id = await CreerEtConfirmerAsync(5);
        _horloge.Maintenant = new DateTime(2026, 12, 15, 0, 0, 0);

        var resultat = await _service.ModifierSiegesAsync(id, new[] { 8 });

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Modifier_avec_un_mauvais_nombre_de_sieges_est_refuse()
    {
        int id = await CreerEtConfirmerAsync(5);

        var resultat = await _service.ModifierSiegesAsync(id, new[] { 8, 9 });

        Assert.False(resultat.Succes);
    }

    [Fact]
    public async Task Modifier_une_reservation_en_attente_de_paiement_est_refuse()
    {
        int id = await CreerAsync(5);

        var resultat = await _service.ModifierSiegesAsync(id, new[] { 8 });

        Assert.False(resultat.Succes);
    }

    // ---------------- Aperçu du prix ----------------

    [Fact]
    public async Task L_apercu_du_prix_calcule_le_total_sans_rien_reserver()
    {
        var demande = new CreerReservationDto
        {
            DepartId = DepartId,
            Passagers = new List<PassagerDemandeDto> { Adulte(null) }
        };

        var apercu = await _service.ApercuPrixAsync(demande);

        Assert.True(apercu.Succes);
        Assert.Equal(5000, apercu.Prix!.TotalFcfa);
        Assert.Empty(_paiement.Demandes);
        Assert.Equal(EtatSiege.Libre, await EtatDuSiege(5));
    }

    [Fact]
    public async Task L_apercu_du_prix_refuse_une_liste_de_passagers_invalide()
    {
        var demande = new CreerReservationDto
        {
            DepartId = DepartId,
            Passagers = new List<PassagerDemandeDto>
            {
                new() { Nom = "MENDENG", Prenom = "Lea", Age = 8 }
            }
        };

        var apercu = await _service.ApercuPrixAsync(demande);

        Assert.False(apercu.Succes);
    }
}
