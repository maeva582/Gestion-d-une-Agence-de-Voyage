using System.Net.Http;
using AgenceVoyage.Shared.Dtos;

namespace AgenceVoyage.Client.Services;

// Partie de ApiClient dédiée aux promotions (écran de l'administrateur et vérification d'un code par le client).
public sealed partial class ApiClient
{
    public Task<List<PromotionDto>> GetPromotionsAsync() =>
        GetAsync<List<PromotionDto>>("api/promotions");

    public Task<PromotionDto> CreatePromotionAsync(SavePromotionRequest request) =>
        PostAsync<PromotionDto>("api/promotions", request);

    public Task<PromotionDto> UpdatePromotionAsync(Guid id, SavePromotionRequest request) =>
        PutAsync<PromotionDto>($"api/promotions/{id}", request);

    public async Task DeletePromotionAsync(Guid id)
    {
        using var response = await SendAsync(() => _http.DeleteAsync($"api/promotions/{id}"));
        await EnsureSuccessAsync(response);
    }

    // Pour le module Réservation : le code saisi est-il valable, et quelle réduction donne-t-il ?
    public Task<PromoCheckResult> CheckPromoAsync(string code) =>
        GetAsync<PromoCheckResult>("api/promotions/check?code=" + Uri.EscapeDataString(code ?? string.Empty));

    public Task<LoyaltyDto> GetLoyaltyAsync() => GetAsync<LoyaltyDto>("api/loyalty/me");
}
