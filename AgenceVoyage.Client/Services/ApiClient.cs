using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgenceVoyage.Shared.Dtos;

namespace AgenceVoyage.Client.Services;

// Erreur renvoyée par le serveur, avec un message lisible pour l'utilisateur.
public sealed class ApiException(string message) : Exception(message);

// Envoie les requêtes HTTP au serveur et transforme les réponses en objets C#.
// Si le jeton d'accès a expiré, il en demande un nouveau tout seul puis refait la requête.
public sealed partial class ApiClient
{
    // Mêmes réglages que le serveur : noms en camelCase, énumérations en texte.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public ApiClient(string baseUrl)
    {
        // Serveur local : inutile de chercher un proxy (cela peut figer l'écran).
        var handler = new SocketsHttpHandler
        {
            UseProxy = false,
            ConnectTimeout = TimeSpan.FromSeconds(5)
        };

        _http = new HttpClient(handler)
        {
            BaseAddress = new Uri(baseUrl),
            Timeout = TimeSpan.FromSeconds(20)
        };
    }

    public string BaseUrl => _http.BaseAddress!.ToString();

    // Donne le jeton de renouvellement actuel (fourni par l'application).
    public Func<string?>? RefreshTokenProvider { get; set; }

    // Appelé quand de nouveaux jetons ont été obtenus.
    public Action<AuthResponse>? TokensRenewed { get; set; }

    // Appelé quand la session ne peut plus être renouvelée : il faut se reconnecter.
    public Action? SessionExpired { get; set; }

    // Après la connexion, le jeton est ajouté automatiquement à chaque requête.
    public void SetToken(string? accessToken) =>
        _http.DefaultRequestHeaders.Authorization =
            accessToken is null ? null : new AuthenticationHeaderValue("Bearer", accessToken);

    public Task<AuthResponse> LoginAsync(LoginRequest request) =>
        PostAsync<AuthResponse>("api/auth/login", request);

    public Task<AuthResponse> RegisterAsync(RegisterRequest request) =>
        PostAsync<AuthResponse>("api/auth/register", request);

    public Task<UserDto> MeAsync() => GetAsync<UserDto>("api/auth/me");

    public async Task LogoutAsync(string refreshToken)
    {
        using var response = await SendAsync(() =>
            _http.PostAsJsonAsync("api/auth/logout", new RefreshRequest(RefreshTokenProvider?.Invoke() ?? refreshToken), Json));
        await EnsureSuccessAsync(response);
    }

    private async Task<T> PostAsync<T>(string url, object body)
    {
        using var response = await SendAsync(() => _http.PostAsJsonAsync(url, body, Json));
        return await ReadAsync<T>(response);
    }

    private async Task<T> GetAsync<T>(string url)
    {
        using var response = await SendAsync(() => _http.GetAsync(url));
        return await ReadAsync<T>(response);
    }

    // Envoie la requête ; si le serveur répond « non autorisé » alors qu'on est connecté,
    // on renouvelle la session et on réessaie une seule fois.
    private async Task<HttpResponseMessage> SendAsync(Func<Task<HttpResponseMessage>> request)
    {
        var response = await SendOnceAsync(request);

        if (response.StatusCode != HttpStatusCode.Unauthorized || RefreshTokenProvider?.Invoke() is null)
        {
            return response;
        }

        response.Dispose();

        if (!await TryRefreshAsync())
        {
            SessionExpired?.Invoke();
            throw new ApiException("Votre session a expiré. Veuillez vous reconnecter.");
        }

        return await SendOnceAsync(request);
    }

    private async Task<HttpResponseMessage> SendOnceAsync(Func<Task<HttpResponseMessage>> request)
    {
        try
        {
            return await request();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ApiException($"Serveur injoignable. Vérifiez qu'il est lancé (adresse : {BaseUrl}).");
        }
    }

    private async Task<bool> TryRefreshAsync()
    {
        await _refreshLock.WaitAsync();
        try
        {
            var token = RefreshTokenProvider?.Invoke();
            if (token is null)
            {
                return false;
            }

            using var response = await SendOnceAsync(() =>
                _http.PostAsJsonAsync("api/auth/refresh", new RefreshRequest(token), Json));
            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            var renewed = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);
            if (renewed is null)
            {
                return false;
            }

            SetToken(renewed.AccessToken);
            TokensRenewed?.Invoke(renewed);
            return true;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<T>(Json)
               ?? throw new ApiException("Réponse invalide du serveur.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        throw new ApiException(await ReadErrorAsync(response));
    }

    // Le serveur répond { "error": "message" } ; on affiche ce message tel quel.
    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var text = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(text);
            if (doc.RootElement.TryGetProperty("error", out var error) && error.GetString() is { } message)
            {
                return message;
            }

            if (doc.RootElement.TryGetProperty("title", out var title) && title.GetString() is { } t)
            {
                return t;
            }
        }
        catch
        {
            // Réponse qui n'est pas du JSON : on retombe sur le message générique.
        }

        return $"Erreur {(int)response.StatusCode}.";
    }
}
