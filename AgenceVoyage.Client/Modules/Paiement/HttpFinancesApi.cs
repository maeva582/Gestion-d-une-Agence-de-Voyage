using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgenceVoyage.Shared.Paiements.Dtos;

namespace AgenceVoyage.Client.Modules.Paiement;

/// <summary>Parle au serveur pour le module D (routes api/finances).</summary>
public class HttpFinancesApi
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        // Le serveur envoie les énumérations en texte ("Reussi"), pas en nombre
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http;

    public HttpFinancesApi(string adresseServeur, string? jeton)
    {
        _http = new HttpClient(new SocketsHttpHandler { UseProxy = false })
        {
            BaseAddress = new Uri(adresseServeur),
            Timeout = TimeSpan.FromSeconds(15)
        };

        if (jeton is not null)
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
    }

    // ---------------- Comptable ----------------

    public Task<ResumeFinancesDto> ResumeAsync() => GetAsync<ResumeFinancesDto>("api/finances/resume");

    public Task<List<LignePaiementDto>> PaiementsAsync() => GetAsync<List<LignePaiementDto>>("api/finances/paiements");

    public Task<List<LigneRemboursementDto>> RemboursementsAsync() =>
        GetAsync<List<LigneRemboursementDto>>("api/finances/remboursements");

    /// <summary>Encaisse une réservation au guichet.</summary>
    public Task<ResultatActionDto> EncaisserAsync(int reservationId, EncaisserRequeteDto requete) =>
        PostAsync<ResultatActionDto>($"api/finances/paiements/{reservationId}/encaisser", requete);

    /// <summary>PDF des billets d'une réservation (null s'il n'y a pas encore de billets).</summary>
    public async Task<byte[]?> BilletsPdfAsync(int reservationId)
    {
        using var reponse = await _http.GetAsync($"api/finances/paiements/{reservationId}/billets-pdf");
        if (reponse.StatusCode == HttpStatusCode.NotFound)
            return null;

        Verifier(reponse);
        return await reponse.Content.ReadAsByteArrayAsync();
    }

    /// <param name="action">valider, refuser ou verser</param>
    public Task<ResultatActionDto> ActionRemboursementAsync(Guid id, string action) =>
        PostAsync<ResultatActionDto>($"api/finances/remboursements/{id}/{action}", new { });

    // ---------------- Contrôleur ----------------

    public Task<List<BilletDto>> BilletsAsync() => GetAsync<List<BilletDto>>("api/finances/billets");

    public Task<ResultatValidationBilletDto> ValiderBilletAsync(ValiderBilletRequeteDto requete) =>
        PostAsync<ResultatValidationBilletDto>("api/finances/billets/valider", requete);

    public async Task<byte[]?> ImageQrAsync(string numero)
    {
        using var reponse = await _http.GetAsync($"api/finances/billets/{Uri.EscapeDataString(numero)}/qr");
        return reponse.IsSuccessStatusCode ? await reponse.Content.ReadAsByteArrayAsync() : null;
    }

    // ---------------- Outils ----------------

    private async Task<T> GetAsync<T>(string url)
    {
        using var reponse = await _http.GetAsync(url);
        Verifier(reponse);
        return (await reponse.Content.ReadFromJsonAsync<T>(Options))!;
    }

    private async Task<T> PostAsync<T>(string url, object corps)
    {
        using var reponse = await _http.PostAsJsonAsync(url, corps, Options);
        Verifier(reponse);
        return (await reponse.Content.ReadFromJsonAsync<T>(Options))!;
    }

    private static void Verifier(HttpResponseMessage reponse)
    {
        if (reponse.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            throw new HttpRequestException("Accès refusé : cet écran est réservé à un autre rôle.");

        reponse.EnsureSuccessStatusCode();
    }
}
