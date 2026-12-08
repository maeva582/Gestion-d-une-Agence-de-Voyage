using System.Windows;
using AgenceVoyage.Client.Services;
using AgenceVoyage.Shared.Dtos;

namespace AgenceVoyage.Client.Views;

// Fenêtre de création ou de modification d'une promotion.
public partial class PromotionWindow : Window
{
    private readonly PromotionDto? _existing;

    public PromotionWindow(PromotionDto? existing = null)
    {
        InitializeComponent();
        _existing = existing;

        if (existing is not null)
        {
            TitleText.Text = "Modifier la promotion";
            CodeBox.Text = existing.Code;
            PercentBox.Text = existing.Pourcentage.ToString();
            StartPicker.SelectedDate = existing.DateDebut;
            EndPicker.SelectedDate = existing.DateFin.Date;
            ActiveBox.IsChecked = existing.Actif;
        }
    }

    private async void OnSave(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";

        if (!int.TryParse(PercentBox.Text.Trim(), out var percent))
        {
            ErrorText.Text = "La réduction doit être un nombre entier.";
            return;
        }

        if (EndPicker.SelectedDate is not { } end)
        {
            ErrorText.Text = "La date de fin est obligatoire.";
            return;
        }

        var request = new SavePromotionRequest(
            CodeBox.Text.Trim(), percent, StartPicker.SelectedDate, end, ActiveBox.IsChecked == true);

        try
        {
            if (_existing is null)
            {
                await App.Api.CreatePromotionAsync(request);
            }
            else
            {
                await App.Api.UpdatePromotionAsync(_existing.Id, request);
            }

            DialogResult = true;
        }
        catch (ApiException ex)
        {
            ErrorText.Text = ex.Message;
        }
    }
}
