using System.Windows.Input;
using AgenceVoyage.Client.Services;

namespace AgenceVoyage.Client.ViewModels;

/// <summary>Navigation entre les pages du menu de gauche.</summary>
public class MainViewModel : ViewModelBase
{
    private readonly IReservationApi _api;
    private ViewModelBase? _pageCourante;

    public MainViewModel(IReservationApi api)
    {
        _api = api;

        AllerReserverCommand = new RelayCommand(() => Naviguer(new ReserverViewModel(_api)));
        AllerReservationsCommand = new RelayCommand(() => Naviguer(new MesReservationsViewModel(_api)));
        AllerListeAttenteCommand = new RelayCommand(() => Naviguer(new ListeAttenteViewModel(_api)));
        AllerHistoriqueCommand = new RelayCommand(() => Naviguer(new HistoriqueViewModel(_api)));
        AllerAvisCommand = new RelayCommand(() => Naviguer(new AvisViewModel(_api)));

        // Première page affichée
        Naviguer(new ReserverViewModel(_api));
    }

    public ViewModelBase? PageCourante
    {
        get => _pageCourante;
        private set => SetProperty(ref _pageCourante, value);
    }

    public ICommand AllerReserverCommand { get; }
    public ICommand AllerReservationsCommand { get; }
    public ICommand AllerListeAttenteCommand { get; }
    public ICommand AllerHistoriqueCommand { get; }
    public ICommand AllerAvisCommand { get; }

    private async void Naviguer(ViewModelBase page)
    {
        // Une nouvelle page à chaque fois : les données sont toujours rechargées
        PageCourante = page;

        if (page is IPage chargeable)
            await chargeable.ChargerAsync();
    }
}
