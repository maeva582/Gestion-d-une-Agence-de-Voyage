using AgenceVoyage.Shared.Dtos;

namespace AgenceVoyage.Client.Services;

// Partie de ApiClient dédiée au journal des actions.
public sealed partial class ApiClient
{
    public Task<List<AuditEntryDto>> GetAuditAsync(string? search = null, int take = 200)
    {
        var url = $"api/audit?take={take}";
        if (!string.IsNullOrWhiteSpace(search))
        {
            url += "&search=" + Uri.EscapeDataString(search.Trim());
        }

        return GetAsync<List<AuditEntryDto>>(url);
    }
}
