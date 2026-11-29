namespace AgenceVoyage.Server.Security;

// Réglages des jetons, lus dans la section "Jwt" de appsettings.json.
public sealed class JwtOptions
{
    public string Issuer { get; set; } = "AgenceVoyage";
    public string Audience { get; set; } = "AgenceVoyage.Client";
    public string SigningKey { get; set; } = "";
    public int AccessTokenMinutes { get; set; } = 60;
    public int RefreshTokenDays { get; set; } = 30;
}
