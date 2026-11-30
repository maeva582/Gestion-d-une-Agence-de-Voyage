
using System.Windows;
using AgenceVoyage.Client.ViewModels;

namespace AgenceVoyage.Client.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _vm = new();
    private bool _isPasswordVisible;

    public LoginWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        _vm.LoggedIn += OnLoggedIn;
    }

    private void PasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (!_isPasswordVisible)
            _vm.Password = PasswordInput.Password;
    }

    private void OnTogglePasswordVisibility(object sender, RoutedEventArgs e)
    {
        if (_isPasswordVisible)
        {
            PasswordInput.Password = PasswordVisibleInput.Text;
            PasswordVisibleInput.Visibility = Visibility.Collapsed;
            PasswordInput.Visibility = Visibility.Visible;
            TogglePasswordButton.Content = "👁";
            PasswordInput.Focus();
        }
        else
        {
            PasswordVisibleInput.Text = PasswordInput.Password;
            PasswordInput.Visibility = Visibility.Collapsed;
            PasswordVisibleInput.Visibility = Visibility.Visible;
            TogglePasswordButton.Content = "👁̸";
            PasswordVisibleInput.Focus();
            PasswordVisibleInput.CaretIndex = PasswordVisibleInput.Text.Length;
        }

        _isPasswordVisible = !_isPasswordVisible;
    }

    private void OnLoggedIn()
    {
        var main = new MainWindow();
        Application.Current.MainWindow = main;
        main.Show();
        Close();
    }
}
