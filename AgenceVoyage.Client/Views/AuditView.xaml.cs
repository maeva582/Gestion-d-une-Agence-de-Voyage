using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AgenceVoyage.Client.Services;

namespace AgenceVoyage.Client.Views;

// Écran de l'administrateur : consultation du journal des actions (connexions, changements de comptes...).
public partial class AuditView : UserControl
{
    public AuditView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var entries = await App.Api.GetAuditAsync(SearchBox.Text);

            // Les dates arrivent en UTC : on les affiche en heure locale.
            AuditGrid.ItemsSource = entries.Select(e => new
            {
                Date = e.DateHeure.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss"),
                e.Utilisateur,
                e.Action,
                e.Entite,
                e.Details
            }).ToList();

            CountText.Foreground = Brushes.Gray;
            CountText.Text = $"{entries.Count} action(s) affichée(s), les plus récentes en premier.";
        }
        catch (ApiException ex)
        {
            CountText.Foreground = Brushes.IndianRed;
            CountText.Text = ex.Message;
        }
    }

    private async void OnRefresh(object sender, RoutedEventArgs e) => await LoadAsync();
}
