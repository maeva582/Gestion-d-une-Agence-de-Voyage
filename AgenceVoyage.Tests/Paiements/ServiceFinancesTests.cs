using AgenceVoyage.Server.Paiements.Services;
using AgenceVoyage.Server.Reservations.Models;
using AgenceVoyage.Server.Reservations.Simulations;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Paiements.Dtos;
using Xunit;
using DemandePaiementC = AgenceVoyage.Shared.Reservations.Contrats.DemandePaiementDto;
using DemandeRemboursementC = AgenceVoyage.Shared.Reservations.Contrats.DemandeRemboursementDto;

namespace AgenceVoyage.Tests.Paiements;

/// <summary>Vérifie le parcours complet : réservation (module C) → paiement → billets → contrôle → remboursement.</summary>
public class ServiceFinancesTests
{
    private readonly RegistreFinances _registre = new();
    private readonly StockageReservationsMemoire _reservations = new();
    private readonly PaiementServiceModuleD _paiements;
    private readonly RemboursementServiceModuleD _remboursements;
    private readonly ServiceFinances _finances;

    public ServiceFinancesTests()
    {
        var generateur = new GenerateurBillet("cle-de-test-pour-les-billets-2026");
        _paiements = new PaiementServiceModuleD(_registre, TimeProvider.System);
        _remboursements = new RemboursementServiceModuleD(_registre, TimeProvider.System);
        _finances = new ServiceFinances(_registre, _reservations, generateur, new ValidateurBillet(generateur));
    }

    // Crée une réservation de deux passagers dans le module C, puis la demande de paiement au module D
    private async Task<Reservation> ReserverAsync(int montant = 33000)
    {
        var reservation = await _reservations.AjouterAsync(new Reservation
        {
            ClientId = 1,
            DepartId = 7,
            Statut = StatutReservation.EnAttente,
            DateCreation = DateTime.Now,
            ExpireLe = DateTime.Now.AddMinutes(30),
            VilleDepart = "Yaoundé",
            VilleArrivee = "Douala",
            DateHeureDepart = DateTime.Today.AddDays(3).AddHours(8),
            MontantTotalFcfa = montant,
            Passagers =
            {
                new PassagerReservation { Prenom = "Aïcha", Nom = "Bello", SiegeId = 12 },
                new PassagerReservation { Prenom = "Paul", Nom = "Mbarga", SiegeId = 13 }
            }
        });

        await _paiements.DemanderPaiementAsync(new DemandePaiementC
        {
            ReservationId = reservation.Id,
            Reference = reservation.Reference,
            MontantFcfa = montant,
            ExpireLe = reservation.ExpireLe
        });

        return reservation;
    }

    [Fact]
    public async Task Une_nouvelle_reservation_donne_un_paiement_en_attente_sans_billet()
    {
        await ReserverAsync();

        var paiements = await _finances.PaiementsAsync();

        Assert.Single(paiements);
        Assert.Equal(StatutPaiement.EnAttente, paiements[0].Statut);
        Assert.Empty(await _finances.BilletsAsync());
    }

    [Fact]
    public async Task Une_reservation_confirmee_donne_un_paiement_reussi_et_un_billet_par_passager()
    {
        var reservation = await ReserverAsync();
        reservation.Statut = StatutReservation.Confirmee;

        var paiements = await _finances.PaiementsAsync();
        var billets = await _finances.BilletsAsync();

        Assert.Equal(StatutPaiement.Reussi, paiements[0].Statut);
        Assert.Equal(2, billets.Count);
        Assert.All(billets, b => Assert.Equal(StatutBillet.Valide, b.Statut));

        // Les billets ne sont créés qu'une seule fois
        await _finances.SynchroniserAsync();
        Assert.Equal(2, (await _finances.BilletsAsync()).Count);
    }

    [Fact]
    public async Task Une_reservation_expiree_donne_un_paiement_echoue()
    {
        var reservation = await ReserverAsync();
        reservation.Statut = StatutReservation.Expiree;

        var paiements = await _finances.PaiementsAsync();

        Assert.Equal(StatutPaiement.Echoue, paiements[0].Statut);
    }

    [Fact]
    public async Task Le_controleur_valide_un_billet_une_seule_fois()
    {
        var reservation = await ReserverAsync();
        reservation.Statut = StatutReservation.Confirmee;
        var billet = (await _finances.BilletsAsync())[0];

        var premier = _finances.ValiderBillet(new ValiderBilletRequeteDto { CodeOuNumero = billet.CodeQr });
        var deuxieme = _finances.ValiderBillet(new ValiderBilletRequeteDto { CodeOuNumero = billet.Numero });

        Assert.True(premier.Accepte);
        Assert.False(deuxieme.Accepte);
    }

    [Fact]
    public async Task Une_annulation_apres_paiement_annule_les_billets()
    {
        var reservation = await ReserverAsync();
        reservation.Statut = StatutReservation.Confirmee;
        await _finances.SynchroniserAsync();

        reservation.Statut = StatutReservation.Annulee;
        var billets = await _finances.BilletsAsync();

        Assert.All(billets, b => Assert.Equal(StatutBillet.Annule, b.Statut));
    }

    [Fact]
    public async Task Un_petit_remboursement_peut_etre_verse_par_le_comptable()
    {
        var reservation = await ReserverAsync();
        await _remboursements.DemanderRemboursementAsync(new DemandeRemboursementC
        {
            ReservationId = reservation.Id, MontantRemboursableFcfa = 26400, Motif = "Annulation client"
        });
        var remboursement = (await _finances.RemboursementsAsync())[0];

        Assert.Equal(StatutRemboursement.Valide, remboursement.Statut);
        Assert.True(_finances.MarquerVerse(remboursement.Id).Succes);
        Assert.Equal(26400, (await _finances.ResumeAsync()).TotalRembourseFcfa);
    }

    [Fact]
    public async Task Au_dela_de_50000_FCFA_seul_l_administrateur_peut_valider()
    {
        var reservation = await ReserverAsync(montant: 80000);
        await _remboursements.DemanderRemboursementAsync(new DemandeRemboursementC
        {
            ReservationId = reservation.Id, MontantRemboursableFcfa = 64000, Motif = "Annulation client"
        });
        var remboursement = (await _finances.RemboursementsAsync())[0];

        Assert.Equal(StatutRemboursement.EnAttente, remboursement.Statut);
        Assert.False(_finances.ValiderRemboursement(remboursement.Id, estAdministrateur: false).Succes);
        Assert.True(_finances.ValiderRemboursement(remboursement.Id, estAdministrateur: true).Succes);
    }
}
