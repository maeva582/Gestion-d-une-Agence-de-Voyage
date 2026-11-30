using AgenceVoyage.Shared.Dtos;

namespace AgenceVoyage.Client.Services;

// Garde en mémoire la personne connectée et ses jetons.
public sealed class SessionService
{
    public AuthResponse? Current { get; private set; }

    public UserDto? User => Current?.User;

    public bool IsLoggedIn => Current is not null;

    public void Start(AuthResponse response) => Current = response;

    public void Clear() => Current = null;
}
