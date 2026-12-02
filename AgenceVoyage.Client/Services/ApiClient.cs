using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgenceVoyage.Shared.Dtos;
using System.Net.Http;

namespace AgenceVoyage.Client.Services;

// Erreur renvoyée par le serveur, avec un message lisible pour l'utilisateur.
public sealed class ApiException(string message) : Exception(message);

// Envoie les requêtes HTTP au serveur et transforme les réponses en objets C#.
public sealed partial class ApiClient
{
    // Mêmes réglages que le serveur : noms en camelCase, énumérations en texte.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http;
    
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
            _http.PostAsJsonAsync("api/auth/logout", new RefreshRequest(refreshToken), Json));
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

    private async Task<HttpResponseMessage> SendAsync(Func<Task<HttpResponseMessage>> request)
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
