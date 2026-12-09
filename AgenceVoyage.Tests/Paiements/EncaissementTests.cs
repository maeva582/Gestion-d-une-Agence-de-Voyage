using AgenceVoyage.Server.Paiements.Services;
using AgenceVoyage.Server.Reservations.Models;
using AgenceVoyage.Server.Reservations.Simulations;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Paiements.Dtos;
using AgenceVoyage.Shared.Paiements.Enums;
using Xunit;
using DemandePaiementC = AgenceVoyage.Shared.Reservations.Contrats.DemandePaiementDto;

namespace AgenceVoyage.Tests.Paiements;

/// <summary>Encaissement au guichet : espèces, Mobile Money, carte, et billets à imprimer.</summary>
public class EncaissementTests
{
    private readonly RegistreFinances _registre = new();
    private readonly StockageReservationsMemoire _reservations = new();
    private readonly FausseConfirmation _confirmation;
    private readonly ServiceFinances _finances;

    public EncaissementTests()
    {
        var generateur = new GenerateurBillet("cle-de-test-pour-les-billets-2026");
        _confirmation = new FausseConfirmation(_reservations);
        _finances = new ServiceFinances(_registre, _reservations, generateur,
            new ValidateurBillet(generateur), new SimulateurPaiement(), _confirmation);
    }

    // Remplace le module C : confirme la réservation, ou refuse si on le demande
    private sealed class FausseConfirmation(StockageReservationsMemoire reservations) : IConfirmationReservation
    {
        public bool Refuser { get; set; }

        public async Task<(bool Succes, string Message)> ConfirmerAsync(int reservationId)
        {
            var reservation = await reservations.ObtenirAsync(reservationId);
            if (Refuser)
            {
                reservation!.Statut = StatutReservation.Expiree;
                return (false, "Le délai de 30 minutes est dépassé.");
            }

            reservation!.Statut = StatutReservation.Confirmee;
            return (true, "Réservation confirmée.");
        }
    }

    private async Task<Reservation> ReserverAsync(int montant = 10000)
    {
        var reservation = await _reservations.AjouterAsync(new Reservation
        {
            ClientId = 1,
            DepartId = 3,
            Statut = StatutReservation.EnAttente,
            DateCreation = DateTime.Now,
            ExpireLe = DateTime.Now.AddMinutes(30),
            VilleDepart = "Yaoundé",
            VilleArrivee = "Douala",
            DateHeureDepart = DateTime.Today.AddDays(1).AddHours(8),
            MontantTotalFcfa = montant,
            Passagers =
            {
                new PassagerReservation { Prenom = "Aïcha", Nom = "Bello", SiegeId = 4 },
                new PassagerReservation { Prenom = "Paul", Nom = "Mbarga", SiegeId = 5 }
            }
        });

        await new PaiementServiceModuleD(_registre, TimeProvider.System).DemanderPaiementAsync(new DemandePaiementC
        {
            ReservationId = reservation.Id,
            Reference = reservation.Reference,
            MontantFcfa = montant,
            ExpireLe = reservation.ExpireLe
        });

        return reservation;
    }

    [Fact]
    public async Task Encaisser_en_especes_confirme_et_cree_les_billets()
    {
        var reservation = await ReserverAsync();

        var resultat = await _finances.EncaisserAsync(reservation.Id,
            new EncaisserRequeteDto { Mode = ModeEncaissement.Especes, MontantRecuFcfa = 15000 });

        Assert.True(resultat.Succes);
        Assert.Contains("Monnaie à rendre : 5000 FCFA", resultat.Message);
        Assert.Equal(StatutReservation.Confirmee, reservation.Statut);
        Assert.Equal(2, _finances.BilletsDeLaReservation(reservation.Id).Count);

        var paiement = (await _finances.PaiementsAsync())[0];
        Assert.Equal(StatutPaiement.Reussi, paiement.Statut);
        Assert.Equal(ModeEncaissement.Especes, paiement.Mode);
    }

    [Fact]
    public async Task Une_somme_recue_insuffisante_est_refusee()
    {
        var reservation = await ReserverAsync();

        var resultat = await _finances.EncaisserAsync(reservation.Id,
            new EncaisserRequeteDto { Mode = ModeEncaissement.Especes, MontantRecuFcfa = 5000 });

        Assert.False(resultat.Succes);
        Assert.Equal(StatutReservation.EnAttente, reservation.Statut);
    }

    [Fact]
    public async Task Un_Mobile_Money_refuse_ne_confirme_pas_la_reservation()
    {
        var reservation = await ReserverAsync();

        var resultat = await _finances.EncaisserAsync(reservation.Id,
            new EncaisserRequeteDto { Mode = ModeEncaissement.MobileMoney, Telephone = "690123000" });

        Assert.False(resultat.Succes);
        Assert.Contains("Solde insuffisant", resultat.Message);
        Assert.Equal(StatutReservation.EnAttente, reservation.Statut);
        Assert.Empty(_finances.BilletsDeLaReservation(reservation.Id));
    }

    [Fact]
    public async Task Une_carte_valide_est_encaissee()
    {
        var reservation = await ReserverAsync();

        var resultat = await _finances.EncaisserAsync(reservation.Id,
            new EncaisserRequeteDto { Mode = ModeEncaissement.Carte, NumeroCarte = "4111 1111 1111 1111" });

        Assert.True(resultat.Succes);
        Assert.Equal(StatutReservation.Confirmee, reservation.Statut);
    }

    [Fact]
    public async Task On_ne_peut_pas_encaisser_deux_fois()
    {
        var reservation = await ReserverAsync();
        await _finances.EncaisserAsync(reservation.Id, new EncaisserRequeteDto { Mode = ModeEncaissement.Especes });

        var deuxieme = await _finances.EncaisserAsync(reservation.Id, new EncaisserRequeteDto { Mode = ModeEncaissement.Especes });

        Assert.False(deuxieme.Succes);
    }

    [Fact]
    public async Task Si_la_reservation_a_expire_l_argent_est_rembourse_entierement()
    {
        var reservation = await ReserverAsync(montant: 10000);
        _confirmation.Refuser = true;

        var resultat = await _finances.EncaisserAsync(reservation.Id, new EncaisserRequeteDto { Mode = ModeEncaissement.Especes });
        var remboursements = await _finances.RemboursementsAsync();

        Assert.False(resultat.Succes);
        Assert.Single(remboursements);
        Assert.Equal(10000, remboursements[0].MontantFcfa);
        Assert.Empty(_finances.BilletsDeLaReservation(reservation.Id));
    }
}
