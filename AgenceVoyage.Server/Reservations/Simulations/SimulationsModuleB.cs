using System.Globalization;
using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Server.Reservations.Simulations;

/// <summary>
/// Fausse version du service des départs du module B.
/// Elle invente des départs pour n'importe quelle date, avec des tarifs d'exemple.
/// </summary>
public class DepartServiceSimule : IDepartService
{
    private record ModeleDepart(string Ligne, string Depart, string Arrivee, int Heure, TypeBus Type, int TarifFcfa);

    private const int PlacesClassique = 70;
    private const int PlacesVip = 45;
    private const int PlacesDejaOccupees = 10;

    private static readonly ModeleDepart[] Modeles =
    {
        new("Yaoundé–Douala", "Yaoundé", "Douala", 8, TypeBus.Classique, 5000),
        new("Yaoundé–Douala", "Yaoundé", "Douala", 14, TypeBus.Classique, 5000),
        new("Yaoundé–Douala", "Yaoundé", "Douala", 9, TypeBus.Vip, 8000),
        new("Yaoundé–Douala", "Yaoundé", "Douala", 15, TypeBus.Vip, 8000),
        new("Yaoundé–Douala", "Douala", "Yaoundé", 8, TypeBus.Classique, 5000),
        new("Yaoundé–Douala", "Douala", "Yaoundé", 9, TypeBus.Vip, 8000),
        new("Yaoundé–Ngaoundéré", "Yaoundé", "Ngaoundéré", 18, TypeBus.Classique, 15000),
        new("Yaoundé–Ngaoundéré", "Yaoundé", "Ngaoundéré", 19, TypeBus.Vip, 22000)
    };

    public Task<IReadOnlyList<DepartDto>> RechercherAsync(CritereRechercheDto critere)
    {
        ArgumentNullException.ThrowIfNull(critere);

        IReadOnlyList<DepartDto> resultats = GenererDeparts(critere.Date)
            .Where(d => MemeVille(d.VilleDepart, critere.VilleDepart))
            .Where(d => MemeVille(d.VilleArrivee, critere.VilleArrivee))
            .Where(d => critere.TypeDeBus is null || d.TypeDeBus == critere.TypeDeBus)
            .Where(d => d.PlacesRestantes >= critere.NombrePlaces)
            .OrderBy(d => d.DateHeureDepart)
            .ToList();

        return Task.FromResult(resultats);
    }

    public Task<DepartDto?> ObtenirAsync(int departId)
    {
        return Task.FromResult(TrouverDepart(departId));
    }

    public Task<IReadOnlyList<SiegeDto>> ObtenirSiegesAsync(int departId)
    {
        var depart = TrouverDepart(departId);

        IReadOnlyList<SiegeDto> sieges = depart is null
            ? new List<SiegeDto>()
            : Enumerable.Range(1, depart.NombrePlacesTotal)
                .Select(numero => new SiegeDto
                {
                    Id = departId * 1000 + numero,
                    Numero = numero,
                    Rangee = (numero - 1) / 4 + 1,
                    Colonne = (numero - 1) % 4 + 1
                })
                .ToList();

        return Task.FromResult(sieges);
    }

    // L'identifiant d'un départ contient sa date : 2026112903 = date 20261129, départ n°3
    private static DepartDto? TrouverDepart(int departId)
    {
        string dateTexte = (departId / 100).ToString(CultureInfo.InvariantCulture);

        if (!DateOnly.TryParseExact(dateTexte, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return null;

        return GenererDeparts(date).FirstOrDefault(d => d.Id == departId);
    }

    private static List<DepartDto> GenererDeparts(DateOnly date)
    {
        int prefixe = int.Parse(date.ToString("yyyyMMdd", CultureInfo.InvariantCulture)) * 100;
        var departs = new List<DepartDto>();

        for (int i = 0; i < Modeles.Length; i++)
        {
            var modele = Modeles[i];
            int total = modele.Type == TypeBus.Vip ? PlacesVip : PlacesClassique;

            departs.Add(new DepartDto
            {
                Id = prefixe + i + 1,
                NomLigne = modele.Ligne,
                VilleDepart = modele.Depart,
                VilleArrivee = modele.Arrivee,
                DateHeureDepart = date.ToDateTime(new TimeOnly(modele.Heure, 0)),
                TypeDeBus = modele.Type,
                TarifAdulteFcfa = modele.TarifFcfa,
                NombrePlacesTotal = total,
                PlacesRestantes = total - PlacesDejaOccupees
            });
        }

        return departs;
    }

    private static bool MemeVille(string a, string b) =>
        string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
}