using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AgenceVoyage.Client.Services;
using AgenceVoyage.Shared.Dtos;

namespace AgenceVoyage.Client.Views;

// Écran de l'administrateur : créer, modifier, activer ou supprimer les codes promo.
public partial class PromotionsView : UserControl
{
    public PromotionsView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            PromoGrid.ItemsSource = await App.Api.GetPromotionsAsync();
        }
        catch (ApiException ex)
        {
            ShowStatus(ex.Message, isError: true);
        }
    }

    private void ShowStatus(string message, bool isError)
    {
        StatusText.Foreground = isError ? Brushes.IndianRed : Brushes.SeaGreen;
        StatusText.Text = message;
    }

    private async void OnNew(object sender, RoutedEventArgs e)
    {
        var dialog = new PromotionWindow { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            ShowStatus("Promotion créée.", isError: false);
            await LoadAsync();
        }
    }

    private async void OnEdit(object sender, RoutedEventArgs e)
    {
        if (PromoGrid.SelectedItem is not PromotionDto promo)
        {
            return;
        }

        var dialog = new PromotionWindow(promo) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            ShowStatus("Promotion modifiée.", isError: false);
            await LoadAsync();
        }
    }

    private async void OnToggle(object sender, RoutedEventArgs e)
    {
        if (PromoGrid.SelectedItem is not PromotionDto promo)
        {
            return;
        }

        try
        {
            await App.Api.UpdatePromotionAsync(promo.Id,
                new SavePromotionRequest(promo.Code, promo.Pourcentage, promo.DateDebut, promo.DateFin, !promo.Actif));
            ShowStatus($"Promotion {promo.Code} {(promo.Actif ? "désactivée" : "activée")}.", isError: false);
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            ShowStatus(ex.Message, isError: true);
        }
    }

    private async void OnDelete(object sender, RoutedEventArgs e)
    {
        if (PromoGrid.SelectedItem is not PromotionDto promo)
        {
            return;
        }

        var answer = MessageBox.Show($"Supprimer la promotion {promo.Code} ?", "Confirmation",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await App.Api.DeletePromotionAsync(promo.Id);
            ShowStatus($"Promotion {promo.Code} supprimée.", isError: false);
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            ShowStatus(ex.Message, isError: true);
        }
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var selected = PromoGrid.SelectedItem is PromotionDto;
        EditButton.IsEnabled = ToggleButton.IsEnabled = DeleteButton.IsEnabled = selected;

        if (PromoGrid.SelectedItem is PromotionDto promo)
        {
            ToggleButton.Content = promo.Actif ? "Désactiver" : "Activer";
        }
    }
}
