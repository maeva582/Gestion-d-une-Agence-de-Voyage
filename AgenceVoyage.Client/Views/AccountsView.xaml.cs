using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AgenceVoyage.Client.Services;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Dtos;

namespace AgenceVoyage.Client.Views;

// Écran de l'administrateur : liste des comptes, création d'un employé, changement de rôle, activation.
public partial class AccountsView : UserControl
{
    private static readonly RoleUtilisateur[] ChangeableRoles =
    [
        RoleUtilisateur.Administrateur, RoleUtilisateur.Comptable, RoleUtilisateur.Controleur, RoleUtilisateur.Support
    ];

    public AccountsView()
    {
        InitializeComponent();

        RoleFilter.ItemsSource = new object[] { "Tous les rôles" }
            .Concat(Enum.GetValues<RoleUtilisateur>().Cast<object>())
            .ToList();
        RoleFilter.SelectedIndex = 0;
        RoleChange.ItemsSource = ChangeableRoles;

        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            RoleUtilisateur? role = RoleFilter.SelectedItem is RoleUtilisateur r ? r : null;
            AccountsGrid.ItemsSource = await App.Api.GetAccountsAsync(SearchBox.Text, role);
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

    private async void OnSearch(object sender, RoutedEventArgs e) => await LoadAsync();

    private async void OnNew(object sender, RoutedEventArgs e)
    {
        var dialog = new NewEmployeeWindow { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
        {
            ShowStatus("Employé créé.", isError: false);
            await LoadAsync();
        }
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AccountsGrid.SelectedItem is not AccountDto account)
        {
            RoleChange.IsEnabled = ChangeRoleButton.IsEnabled = ToggleButton.IsEnabled = false;
            return;
        }

        var changeable = ChangeableRoles.Contains(account.Role);
        RoleChange.IsEnabled = ChangeRoleButton.IsEnabled = changeable;
        RoleChange.SelectedItem = changeable ? account.Role : null;

        ToggleButton.IsEnabled = true;
        ToggleButton.Content = account.Actif ? "Désactiver le compte" : "Activer le compte";
    }

    private async void OnChangeRole(object sender, RoutedEventArgs e)
    {
        if (AccountsGrid.SelectedItem is not AccountDto account || RoleChange.SelectedItem is not RoleUtilisateur role)
        {
            return;
        }

        try
        {
            await App.Api.ChangeRoleAsync(account.Id, role);
            ShowStatus($"Rôle de {account.Prenom} {account.Nom} changé en {role}. Il devra se reconnecter.", isError: false);
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            ShowStatus(ex.Message, isError: true);
        }
    }

    private async void OnToggleActive(object sender, RoutedEventArgs e)
    {
        if (AccountsGrid.SelectedItem is not AccountDto account)
        {
            return;
        }

        try
        {
            await App.Api.SetActiveAsync(account.Id, !account.Actif);
            ShowStatus($"Compte de {account.Prenom} {account.Nom} {(account.Actif ? "désactivé" : "activé")}.", isError: false);
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            ShowStatus(ex.Message, isError: true);
        }
    }
}
