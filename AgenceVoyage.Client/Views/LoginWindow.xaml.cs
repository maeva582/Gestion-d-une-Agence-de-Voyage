using System.Windows;
using AgenceVoyage.Client.ViewModels;

namespace AgenceVoyage.Client.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _vm = new();

    public LoginWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        _vm.LoggedIn += OnLoggedIn;

        // Le mot de passe d'un PasswordBox ne peut pas être lié directement : on le recopie ici.
        PasswordInput.PasswordChanged += (_, _) => _vm.Password = PasswordInput.Password;
    }

    private void OnLoggedIn()
    {
        var main = new MainWindow();
        Application.Current.MainWindow = main;
        main.Show();
        Close();
    }
}
