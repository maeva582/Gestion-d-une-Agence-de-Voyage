
using System.Windows;
using System.Windows.Controls;

namespace AgenceVoyage.Client.Views;

public partial class HomeView : UserControl
{
    public HomeView()
    {
        InitializeComponent();
    }

    public void SetUserInfo(string name, string role, string email)
    {
        WelcomeText.Text = $"Bienvenue, {name} !";
        RoleText.Text = role;
        EmailText.Text = email;
    }

    private async void OnCheckSession(object sender, RoutedEventArgs e)
    {
        ResultText.Text = "Vérification de votre session...";

        try
        {
            // La vérification réelle auprès du serveur
            // sera connectée ici avec votre service d'authentification.
            await System.Threading.Tasks.Task.Delay(500);

            ResultText.Text = "Interface prête. La vérification serveur reste à connecter.";
        }
        catch (Exception ex)
        {
            ResultText.Text = $"Erreur : {ex.Message}";
        }
    }
}
