using System.Windows;
using AgenceVoyage.Client.Services;
using AgenceVoyage.Shared;

namespace AgenceVoyage.Client;

// Écran d'accueil provisoire : montre que la connexion fonctionne et quel espace s'ouvre selon le rôle.
// Les vrais écrans de chaque module viendront s'y brancher.
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var user = App.Session.User!;
        WelcomeText.Text = $"Bienvenue, {user.Prenom} {user.Nom}";
        RoleText.Text = user.Role.ToString();
        EmailText.Text = user.Email;
        SpaceText.Text = DescribeSpace(user.Role);
    }

    private static string DescribeSpace(RoleUtilisateur role) => role switch
    {
        RoleUtilisateur.Administrateur => "Espace administrateur : tableau de bord, lignes, bus, départs, tarifs, comptes et suivi de la flotte (à venir).",
        RoleUtilisateur.Comptable => "Espace comptable : suivi des paiements, remboursements et rapports financiers (à venir).",
        RoleUtilisateur.Controleur => "Espace contrôleur : validation des billets, pesée des bagages, passagers absents (à venir).",
        RoleUtilisateur.Support => "Espace support : réclamations, modification et annulation de réservations (à venir).",
        RoleUtilisateur.Chauffeur => "Espace chauffeur : feuille de route, démarrage du trajet, position et pannes (à venir).",
        _ => "Espace client : recherche de départs, réservation, paiement et billets (à venir)."
    };

    // Le jeton est envoyé au serveur, qui répond avec les informations de la personne connectée.
    private async void OnCheckSession(object sender, RoutedEventArgs e)
    {
        try
        {
            var me = await App.Api.MeAsync();
            ResultText.Foreground = System.Windows.Media.Brushes.LightGreen;
            ResultText.Text = $"Session valide : le serveur me reconnaît comme {me.Prenom} {me.Nom}, rôle {me.Role}.";
        }
        catch (ApiException ex)
        {
            ResultText.Foreground = System.Windows.Media.Brushes.IndianRed;
            ResultText.Text = "Erreur : " + ex.Message;
        }
    }

    private async void OnLogout(object sender, RoutedEventArgs e)
    {
        try
        {
            if (App.Session.Current is { } session)
            {
                await App.Api.LogoutAsync(session.RefreshToken);
            }
        }
        catch (ApiException)
        {
            // Même si le serveur ne répond pas, on ferme la session côté application.
        }

        App.Api.SetToken(null);
        App.Session.Clear();
        App.ShowLogin();
        Close();
    }
}
