namespace AgenceVoyage.Shared.Dtos;

// Formats échangés entre le client WPF et le serveur pour l'authentification.

public sealed record RegisterRequest(
    string Nom,
    string Prenom,
    string Email,
    string Telephone,
    string Password,
    string? PieceIdentite = null);

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshRequest(string RefreshToken);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record UserDto(
    Guid Id,
    string Nom,
    string Prenom,
    string Email,
    string Telephone,
    RoleUtilisateur Role,
    string Langue);

public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAtUtc,
    UserDto User);
