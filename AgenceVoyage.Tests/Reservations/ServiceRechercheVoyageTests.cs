using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Server.Reservations.Simulations;
using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Shared.Reservations.Enums;
using Xunit;

namespace AgenceVoyage.Tests.Reservations;

public class ServiceRechercheVoyageTests
{
    // "Maintenant" dans les tests : le 1er décembre 2026 à 10h00
    private static readonly DateTime Maintenant = new(2026, 12, 1, 10, 0, 0);

    private class HorlogeFixe : IHorloge
    {
        public DateTime Maintenant { get; set; }
    }

    /// <summary>Faux service de départs : renvoie ce qu'on lui donne et retient le dernier critère reçu.</summary>
    private class DepartServiceFactice : IDepartService
    {
        public List<DepartDto> Departs { get; } = new();
        public CritereRechercheDto? DernierCritere { get; private set; }

        public Task<IReadOnlyList<DepartDto>> RechercherAsync(CritereRechercheDto critere)
        {
            DernierCritere = critere;
            return Task.FromResult<IReadOnlyList<DepartDto>>(Departs.ToList());
        }

        public Task<DepartDto?> ObtenirAsync(int departId) =>
            Task.FromResult(Departs.FirstOrDefault(d => d.Id == departId));

        public Task<IReadOnlyList<SiegeDto>> ObtenirSiegesAsync(int departId) =>
            Task.FromResult<IReadOnlyList<SiegeDto>>(new List<SiegeDto>());
    }

    private static CritereRechercheDto Critere(string depart = "Yaoundé", string arrivee = "Douala",
        int places = 1, DateOnly? date = null) => new()
        {
            VilleDepart = depart,
            VilleArrivee = arrivee,
            Date = date ?? new DateOnly(2026, 12, 15),
            NombrePlaces = places
        };

    private static ServiceRechercheVoyage CreerService(IDepartService departService) =>
        new(departService, new HorlogeFixe { Maintenant = Maintenant });

    private static DepartDto DepartAvecPlaces(int placesRestantes) => new()
    {
        Id = 1,
        VilleDepart = "Yaoundé",
        VilleArrivee = "Douala",
        DateHeureDepart = new DateTime(2026, 12, 15, 10, 0, 0),
        NombrePlacesTotal = 70,
        PlacesRestantes = placesRestantes
    };

    [Fact]
    public async Task Une_recherche_valide_retourne_des_departs_tries_par_heure()
    {
        var service = CreerService(new DepartServiceSimule());

        var resultat = await service.RechercherAsync(Critere());

        Assert.True(resultat.EstValide);
        Assert.NotEmpty(resultat.Departs);

        var heures = resultat.Departs.Select(d => d.Depart.DateHeureDepart).ToList();
        Assert.Equal(heures.OrderBy(h => h).ToList(), heures);
    }

    [Fact]
    public async Task La_ville_de_depart_est_obligatoire()
    {
        var service = CreerService(new DepartServiceSimule());

        var resultat = await service.RechercherAsync(Critere(depart: " "));

        Assert.False(resultat.EstValide);
    }

    [Fact]
    public async Task Les_deux_villes_doivent_etre_differentes()
    {
        var service = CreerService(new DepartServiceSimule());

        var resultat = await service.RechercherAsync(Critere(depart: "Douala", arrivee: "douala"));

        Assert.False(resultat.EstValide);
    }

    [Fact]
    public async Task Une_date_passee_est_refusee()
    {
        var service = CreerService(new DepartServiceSimule());

        var resultat = await service.RechercherAsync(Critere(date: new DateOnly(2026, 11, 30)));

        Assert.False(resultat.EstValide);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task Le_nombre_de_passagers_doit_etre_entre_1_et_20(int places)
    {
        var service = CreerService(new DepartServiceSimule());

        var resultat = await service.RechercherAsync(Critere(places: places));

        Assert.False(resultat.EstValide);
    }

    [Fact]
    public async Task Les_departs_deja_partis_aujourd_hui_sont_retires()
    {
        var service = CreerService(new DepartServiceSimule());

        // Aujourd'hui à 10h00 : les départs de 8h et 9h sont partis, ceux de 14h et 15h restent
        var resultat = await service.RechercherAsync(Critere(date: new DateOnly(2026, 12, 1)));

        Assert.Equal(2, resultat.Departs.Count);
        Assert.All(resultat.Departs, d => Assert.True(d.Depart.DateHeureDepart > Maintenant));
    }

    [Fact]
    public async Task Un_depart_sans_place_est_marque_complet()
    {
        var factice = new DepartServiceFactice();
        factice.Departs.Add(DepartAvecPlaces(0));
        var service = CreerService(factice);

        var resultat = await service.RechercherAsync(Critere());

        Assert.True(resultat.Departs[0].EstComplet);
        Assert.False(resultat.Departs[0].PlacesSuffisantes);
    }

    [Fact]
    public async Task Un_depart_avec_trop_peu_de_places_n_est_pas_complet_mais_insuffisant()
    {
        var factice = new DepartServiceFactice();
        factice.Departs.Add(DepartAvecPlaces(3));
        var service = CreerService(factice);

        var resultat = await service.RechercherAsync(Critere(places: 5));

        Assert.False(resultat.Departs[0].EstComplet);
        Assert.False(resultat.Departs[0].PlacesSuffisantes);
    }

    [Fact]
    public async Task Les_villes_sont_nettoyees_avant_d_etre_envoyees_au_module_B()
    {
        var factice = new DepartServiceFactice();
        var service = CreerService(factice);

        await service.RechercherAsync(Critere(depart: "  Yaoundé ", arrivee: " Douala  "));

        Assert.Equal("Yaoundé", factice.DernierCritere!.VilleDepart);
        Assert.Equal("Douala", factice.DernierCritere.VilleArrivee);
    }
}