using System.Net.Http;
using System.Net.Http.Json;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Dtos;

namespace AgenceVoyage.Client.Services;

// Partie de ApiClient dédiée à la gestion des comptes (écran « Comptes et rôles »).
public sealed partial class ApiClient
{
    public Task<List<AccountDto>> GetAccountsAsync(string? search = null, RoleUtilisateur? role = null)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(search))
        {
            parts.Add("search=" + Uri.EscapeDataString(search.Trim()));
        }

        if (role is not null)
        {
            parts.Add("role=" + role.Value);
        }

        var url = "api/accounts" + (parts.Count > 0 ? "?" + string.Join("&", parts) : "");
        return GetAsync<List<AccountDto>>(url);
    }

    public Task<AccountDto> CreateEmployeeAsync(CreateEmployeeRequest request) =>
        PostAsync<AccountDto>("api/accounts/employees", request);

    public Task<AccountDto> ChangeRoleAsync(Guid id, RoleUtilisateur role) =>
        PutAsync<AccountDto>($"api/accounts/{id}/role", new ChangeRoleRequest(role));

    public Task<AccountDto> SetActiveAsync(Guid id, bool actif) =>
        PutAsync<AccountDto>($"api/accounts/{id}/active", new SetActiveRequest(actif));

    private async Task<T> PutAsync<T>(string url, object body)
    {
        using var response = await SendAsync(() => _http.PutAsJsonAsync(url, body, Json));
        return await ReadAsync<T>(response);
    }
}
