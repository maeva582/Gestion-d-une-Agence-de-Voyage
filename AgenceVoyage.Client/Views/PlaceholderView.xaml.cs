using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AgenceVoyage.Client.Services;

namespace AgenceVoyage.Client.Views;

public partial class HomeView : UserControl
{
    public HomeView()
    {
        InitializeComponent();
        var user = App.Session.User!;
        WelcomeText.Text = $"Bienvenue, {user.Prenom}";
        RoleText.Text = user.Role.ToString();
        EmailText.Text = user.Email;
    }

    // Le jeton est envoyé au serveur, qui répond avec les informations de la personne connectée.
    private async void OnCheckSession(object sender, RoutedEventArgs e)
    {
        try
        {
            var me = await App.Api.MeAsync();
            ResultText.Foreground = Brushes.SeaGreen;
            ResultText.Text = $"Session valide : le serveur me reconnaît comme {me.Prenom} {me.Nom}, rôle {me.Role}.";
        }
        catch (ApiException ex)
        {
            ResultText.Foreground = Brushes.IndianRed;
            ResultText.Text = "Erreur : " + ex.Message;
        }
    }
}
