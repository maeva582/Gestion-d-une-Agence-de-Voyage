using AgenceVoyage.Client.Services;
using AgenceVoyage.Shared.Dtos;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgenceVoyage.Client.ViewModels;

// Logique de la fenêtre de connexion / inscription.
public partial class LoginViewModel : ObservableObject
{
    [ObservableProperty] private string _email = "";
    [ObservableProperty] private string _password = "";
    [ObservableProperty] private string _nom = "";
    [ObservableProperty] private string _prenom = "";
    [ObservableProperty] private string _telephone = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    [NotifyPropertyChangedFor(nameof(SubmitText))]
    [NotifyPropertyChangedFor(nameof(ToggleText))]
    private bool _isRegisterMode;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = "";

    // Déclenché quand la connexion a réussi : la fenêtre ouvre alors l'accueil.
    public event Action? LoggedIn;

    public string Title => IsRegisterMode ? "Créer un compte" : "Connexion";

    public string SubmitText => IsRegisterMode ? "Créer mon compte" : "Se connecter";

    public string ToggleText => IsRegisterMode ? "J'ai déjà un compte" : "Pas de compte ? S'inscrire";

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    [RelayCommand]
    private async Task SubmitAsync()
    {
        ErrorMessage = "";
        try
        {
            AuthResponse response = IsRegisterMode
                ? await App.Api.RegisterAsync(new RegisterRequest(Nom, Prenom, Email, Telephone, Password))
                : await App.Api.LoginAsync(new LoginRequest(Email, Password));

            App.Api.SetToken(response.AccessToken);
            App.Session.Start(response);
            LoggedIn?.Invoke();
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void ToggleMode()
    {
        ErrorMessage = "";
        IsRegisterMode = !IsRegisterMode;
    }
}
