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
    var register = IsRegisterMode;
    var (email, password, nom, prenom, telephone) = (Email, Password, Nom, Prenom, Telephone);

    try
    {
        // Task.Run : l'appel réseau se fait hors du thread de l'écran, qui reste fluide.
        AuthResponse response = await Task.Run(() => register
            ? App.Api.RegisterAsync(new RegisterRequest(nom, prenom, email, telephone, password))
            : App.Api.LoginAsync(new LoginRequest(email, password)));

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
