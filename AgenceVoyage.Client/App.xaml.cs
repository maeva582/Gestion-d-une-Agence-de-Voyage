using System.Windows;
using AgenceVoyage.Client.Services;

namespace AgenceVoyage.Client;

public partial class App : Application
{
    // Adresse du serveur : variable d'environnement AGENCE_SERVER, sinon http://localhost:5100
    public static ApiClient Api { get; } =
        new(Environment.GetEnvironmentVariable("AGENCE_SERVER") ?? "http://localhost:5100");

    // Utilisateur actuellement connecté (en mémoire).
    public static SessionService Session { get; } = new();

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
}
