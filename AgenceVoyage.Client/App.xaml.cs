using System.Windows;
using AgenceVoyage.Client.Services;

namespace AgenceVoyage.Client;

public partial class App : Application
{
    // Utilisateur actuellement connecté (en mémoire).
    public static SessionService Session { get; } = new();

    // Adresse du serveur : variable d'environnement AGENCE_SERVER, sinon http://localhost:5100
    public static ApiClient Api { get; } = CreateApi();

    private static ApiClient CreateApi() =>
        new(Environment.GetEnvironmentVariable("AGENCE_SERVER") ?? "http://localhost:5100")
        {
            RefreshTokenProvider = () => Session.Current?.RefreshToken,
            TokensRenewed = renewed => Session.Start(renewed),
            SessionExpired = OnSessionExpired
        };

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShowLogin();
    }

    public static void ShowLogin()
    {
        var login = new Views.LoginWindow();
        Application.Current.MainWindow = login;
        login.Show();
    }

    // La session ne peut plus être renouvelée : retour à la fenêtre de connexion.
    private static void OnSessionExpired()
    {
        Current.Dispatcher.InvokeAsync(() =>
        {
            Api.SetToken(null);
            Session.Clear();

            var others = Current.Windows.OfType<Window>().ToList();
            ShowLogin();
            foreach (var window in others)
            {
                window.Close();
            }

            MessageBox.Show(Current.MainWindow, "Votre session a expiré. Veuillez vous reconnecter.",
                "MELB Voyage", MessageBoxButton.OK, MessageBoxImage.Information);
        });
    }
}
