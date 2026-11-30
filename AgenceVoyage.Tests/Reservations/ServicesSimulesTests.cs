using AgenceVoyage.Server.Reservations.Simulations;
using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Shared.Reservations.Enums;
using Xunit;

namespace AgenceVoyage.Tests.Reservations;

public class DepartServiceSimuleTests
{
    private readonly DepartServiceSimule _service = new();

    private static CritereRechercheDto Critere(string depart = "Yaoundé", string arrivee = "Douala",
        TypeBus? type = null, int places = 1) => new()
        {
            VilleDepart = depart,
            VilleArrivee = arrivee,
            Date = new DateOnly(2026, 12, 15),
            TypeDeBus = type,
            NombrePlaces = places
        };

    [Fact]
    public async Task La_recherche_retourne_les_departs_de_la_ligne_demandee()
    {
        var departs = await _service.RechercherAsync(Critere());

        Assert.NotEmpty(departs);
        Assert.All(departs, d =>
        {
            Assert.Equal("Yaoundé", d.VilleDepart);
            Assert.Equal("Douala", d.VilleArrivee);
            Assert.Equal(new DateTime(2026, 12, 15).Date, d.DateHeureDepart.Date);
        });
    }

    [Fact]
    public async Task La_recherche_peut_filtrer_par_type_de_bus()
    {
        var departs = await _service.RechercherAsync(Critere(type: TypeBus.Vip));

        Assert.NotEmpty(departs);
        Assert.All(departs, d => Assert.Equal(TypeBus.Vip, d.TypeDeBus));
    }

    [Fact]
    public async Task Une_ville_inconnue_ne_donne_aucun_depart()
    {
        var departs = await _service.RechercherAsync(Critere(arrivee: "Atlantis"));

        Assert.Empty(departs);
    }

    [Fact]
    public async Task Les_departs_sans_assez_de_places_sont_exclus()
    {
        var departs = await _service.RechercherAsync(Critere(places: 1000));

        Assert.Empty(departs);
    }

    [Fact]
    public async Task Un_depart_trouve_par_la_recherche_peut_etre_obtenu_par_son_identifiant()
    {
        var departs = await _service.RechercherAsync(Critere());
        var premier = departs[0];

        var obtenu = await _service.ObtenirAsync(premier.Id);

        Assert.NotNull(obtenu);
        Assert.Equal(premier.Id, obtenu!.Id);
    }

    [Fact]
    public async Task Un_identifiant_inconnu_ne_donne_aucun_depart()
    {
        var depart = await _service.ObtenirAsync(1);

        Assert.Null(depart);
    }

    [Fact]
    public async Task Le_plan_des_sieges_a_autant_de_sieges_que_le_bus_a_de_places()
    {
        var departs = await _service.RechercherAsync(Critere(type: TypeBus.Vip));
        var depart = departs[0];

        var sieges = await _service.ObtenirSiegesAsync(depart.Id);

        Assert.Equal(depart.NombrePlacesTotal, sieges.Count);
    }
}

public class PromotionServiceSimuleTests
{
    private readonly PromotionServiceSimule _service = new();

    [Fact]
    public async Task Un_code_valide_est_reconnu_sans_tenir_compte_des_majuscules()
    {
        var promotion = await _service.ValiderCodeAsync("bienvenue10");

        Assert.NotNull(promotion);
        Assert.Equal(10, promotion!.Pourcentage);
    }

    [Fact]
    public async Task Un_code_inconnu_est_refuse()
    {
        var promotion = await _service.ValiderCodeAsync("FAUXCODE");

        Assert.Null(promotion);
    }
}