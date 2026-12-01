using System.Collections.ObjectModel;
using AgenceVoyage.Client.Services;

namespace AgenceVoyage.Client.ViewModels;

/// <summary>Historique des voyages effectués (écran 12).</summary>
public class HistoriqueViewModel : ViewModelBase, IPage
{
    private readonly IReservationApi _api;
    private string _message = string.Empty;

    public HistoriqueViewModel(IReservationApi api)
    {
        _api = api;
    }

    public ObservableCollection<HistoriqueItem> Voyages { get; } = new();

    public string Message
    {
        get => _message;
        private set
        {
            if (SetProperty(ref _message, value))
                OnPropertyChanged(nameof(AMessage));
        }
    }

    public bool AMessage => !string.IsNullOrEmpty(Message);

    public async Task ChargerAsync()
    {
        try
        {
            var historique = await _api.ListerHistoriqueAsync();

            Voyages.Clear();
            foreach (var voyage in historique)
                Voyages.Add(new HistoriqueItem(voyage));

            Message = Voyages.Count == 0 ? "Vous n'avez pas encore effectué de voyage." : string.Empty;
        }
        catch (Exception ex)
        {
            Message = "Impossible de joindre le serveur. Vérifiez qu'AgenceVoyage.Server est bien démarré. (" + ex.Message + ")";
        }
    }
}
