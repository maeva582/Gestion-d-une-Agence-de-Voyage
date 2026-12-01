using System.Windows;
using AgenceVoyage.Client.Services;
using AgenceVoyage.Client.ViewModels;

namespace AgenceVoyage.Client;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel(new HttpReservationApi(App.AdresseServeur));
    }
}
