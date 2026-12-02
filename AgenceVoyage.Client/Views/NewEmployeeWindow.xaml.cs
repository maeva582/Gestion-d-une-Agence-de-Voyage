using System.Windows;
using System.Windows.Controls;
using AgenceVoyage.Client.Services;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Dtos;

namespace AgenceVoyage.Client.Views;

public partial class NewEmployeeWindow : Window
{
    private static readonly RoleUtilisateur[] Roles =
    [
        RoleUtilisateur.Administrateur, RoleUtilisateur.Comptable, RoleUtilisateur.Controleur,
        RoleUtilisateur.Support, RoleUtilisateur.Chauffeur
    ];

    public NewEmployeeWindow()
    {
        InitializeComponent();
        RoleBox.ItemsSource = Roles;
        RoleBox.SelectedIndex = 1;
    }

    // Le numéro de permis n'est demandé que pour un chauffeur.
    private void OnRoleChanged(object sender, SelectionChangedEventArgs e) =>
        PermisPanel.Visibility = RoleBox.SelectedItem is RoleUtilisateur.Chauffeur
            ? Visibility.Visible
            : Visibility.Collapsed;

    private async void OnCreate(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        if (RoleBox.SelectedItem is not RoleUtilisateur role)
        {
            return;
        }

        try
        {
            await App.Api.CreateEmployeeAsync(new CreateEmployeeRequest(
                NomBox.Text.Trim(),
                PrenomBox.Text.Trim(),
                EmailBox.Text.Trim(),
                PhoneBox.Text.Trim(),
                role,
                PasswordInput.Password,
                role == RoleUtilisateur.Chauffeur ? PermisBox.Text.Trim() : null));

            DialogResult = true;
        }
        catch (ApiException ex)
        {
            ErrorText.Text = ex.Message;
        }
    }
}
