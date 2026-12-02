using System.Windows;
using System.Windows.Controls;
using AgenceVoyage.Client.Navigation;
using AgenceVoyage.Client.Services;

namespace AgenceVoyage.Client;

// Coquille de l'application : le menu change selon le rôle, l'écran choisi s'affiche à droite.
// Pour ajouter un écran, on ne touche pas à ce fichier : voir IScreenProvider (dossier Navigation).
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var user = App.Session.User!;
        UserNameText.Text = $"{user.Prenom} {user.Nom}";
        UserRoleText.Text = user.Role.ToString();

        NavList.ItemsSource = NavRegistry.ForRole(user.Role);
        NavList.SelectedIndex = 0;   // l'accueil
    }

    private void OnNavChanged(object sender, SelectionChangedEventArgs e)
    {
        if (NavList.SelectedItem is NavItem item)
        {
            ContentHost.Content = item.CreateView();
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
