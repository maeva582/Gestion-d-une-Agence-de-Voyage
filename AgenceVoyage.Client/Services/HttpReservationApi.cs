using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Shared.Reservations.Dtos;

namespace AgenceVoyage.Client.Services;

/// <summary>Parle au serveur AgenceVoyage.Server en HTTP et JSON.</summary>
public class HttpReservationApi : IReservationApi
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        // Le serveur de A envoie les énumérations en texte ("Confirmee"), pas en nombre
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http;

    public HttpReservationApi(string adresseServeur, string? jeton = null)
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(adresseServeur),
            Timeout = TimeSpan.FromSeconds(15)
        };

        // Jeton JWT de la personne connectée (obtenu via la connexion du module A)
        if (jeton is not null)
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
    }

    // ---------------- Méthodes outils ----------------

    private async Task<T> GetAsync<T>(string url)
    {
        var reponse = await _http.GetAsync(url);
        reponse.EnsureSuccessStatusCode();
        return (await reponse.Content.ReadFromJsonAsync<T>(Options))!;
    }

    private async Task<T> PostAsync<T>(string url, object corps)
    {
        var reponse = await _http.PostAsJsonAsync(url, corps, Options);
        reponse.EnsureSuccessStatusCode();
        return (await reponse.Content.ReadFromJsonAsync<T>(Options))!;
    }

    private async Task<T> PostSansCorpsAsync<T>(string url)
    {
        var reponse = await _http.PostAsync(url, null);
        reponse.EnsureSuccessStatusCode();
        return (await reponse.Content.ReadFromJsonAsync<T>(Options))!;
    }

    private async Task<T> DeleteAsync<T>(string url)
    {
        var reponse = await _http.DeleteAsync(url);
        reponse.EnsureSuccessStatusCode();
        return (await reponse.Content.ReadFromJsonAsync<T>(Options))!;
    }

    // ---------------- Recherche et sièges ----------------

    public Task<ResultatRechercheDto> RechercherAsync(CritereRechercheDto critere) =>
        PostAsync<ResultatRechercheDto>("api/voyages/recherche", critere);

    public async Task<IReadOnlyList<SiegeEtatDto>> ObtenirSiegesAsync(int departId) =>
        await GetAsync<List<SiegeEtatDto>>($"api/voyages/{departId}/sieges");

    // ---------------- Réservation ----------------

    public Task<ResultatApercuPrixDto> ApercuPrixAsync(CreerReservationDto demande) =>
        PostAsync<ResultatApercuPrixDto>("api/reservations/apercu-prix", demande);

    public Task<ResultatCreationReservationDto> CreerReservationAsync(CreerReservationDto demande) =>
        PostAsync<ResultatCreationReservationDto>("api/reservations", demande);

    public Task<ResultatOperationDto> SimulerPaiementAsync(int reservationId) =>
        PostSansCorpsAsync<ResultatOperationDto>($"api/reservations/{reservationId}/confirmer-paiement");

    // ---------------- Mes réservations ----------------

    public async Task<IReadOnlyList<ReservationDto>> ListerReservationsAsync() =>
        await GetAsync<List<ReservationDto>>("api/reservations");

    public Task<ApercuAnnulationDto> ApercuAnnulationAsync(int reservationId) =>
        GetAsync<ApercuAnnulationDto>($"api/reservations/{reservationId}/apercu-annulation");

    public Task<ResultatAnnulationDto> AnnulerAsync(int reservationId) =>
        PostSansCorpsAsync<ResultatAnnulationDto>($"api/reservations/{reservationId}/annuler");

    public Task<ResultatOperationDto> ModifierSiegesAsync(int reservationId, ModifierSiegesDto demande) =>
        PostAsync<ResultatOperationDto>($"api/reservations/{reservationId}/modifier-sieges", demande);

    // ---------------- Historique et avis ----------------

    public async Task<IReadOnlyList<HistoriqueVoyageDto>> ListerHistoriqueAsync() =>
        await GetAsync<List<HistoriqueVoyageDto>>("api/historique");

    public Task<ResultatOperationDto> DeposerAvisAsync(DeposerAvisDto demande) =>
        PostAsync<ResultatOperationDto>("api/avis", demande);

    // ---------------- Liste d'attente ----------------

    public Task<ResultatOperationDto> InscrireListeAttenteAsync(InscriptionListeAttenteDto demande) =>
        PostAsync<ResultatOperationDto>("api/liste-attente", demande);

    public async Task<IReadOnlyList<ListeAttenteDto>> ListerListeAttenteAsync() =>
        await GetAsync<List<ListeAttenteDto>>("api/liste-attente");

    public Task<ResultatOperationDto> QuitterListeAttenteAsync(int inscriptionId) =>
        DeleteAsync<ResultatOperationDto>($"api/liste-attente/{inscriptionId}");

    // ---------------- Passagers fréquents ----------------

    public async Task<IReadOnlyList<PassagerFrequentDto>> ListerPassagersFrequentsAsync() =>
        await GetAsync<List<PassagerFrequentDto>>("api/passagers-frequents");

    public Task<ResultatOperationDto> AjouterPassagerFrequentAsync(AjouterPassagerFrequentDto demande) =>
        PostAsync<ResultatOperationDto>("api/passagers-frequents", demande);
}
