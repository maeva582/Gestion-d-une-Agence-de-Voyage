using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceVoyage.Client.Services;

namespace AgenceVoyage.Client.ViewModels;

/// <summary>Liste d'attente des départs complets (écran 13).</summary>
public class ListeAttenteViewModel : ViewModelBase, IPage
{
    private readonly IReservationApi _api;
    private string _message = string.Empty;

    public ListeAttenteViewModel(IReservationApi api)
    {
        _api = api;
        QuitterCommand = new AsyncRelayCommand(p => QuitterAsync((ListeAttenteItem)p!));
    }

    public ObservableCollection<ListeAttenteItem> Inscriptions { get; } = new();

    public ICommand QuitterCommand { get; }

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
            var inscriptions = await _api.ListerListeAttenteAsync();

            Inscriptions.Clear();
            foreach (var inscription in inscriptions)
                Inscriptions.Add(new ListeAttenteItem(inscription));

            if (Inscriptions.Count == 0)
                Message = "Vous n'êtes inscrit sur aucune liste d'attente. Quand un départ est complet, utilisez le bouton « Liste d'attente » dans les résultats de recherche.";
        }
        catch (Exception ex)
        {
            Message = "Impossible de joindre le serveur. Vérifiez qu'AgenceVoyage.Server est bien démarré. (" + ex.Message + ")";
        }
    }

    private async Task QuitterAsync(ListeAttenteItem inscription)
    {
        try
        {
            var resultat = await _api.QuitterListeAttenteAsync(inscription.Id);

            await ChargerAsync();

            if (!resultat.Succes)
                Message = resultat.Message;
        }
        catch (Exception ex)
        {
            Message = "Impossible de joindre le serveur. (" + ex.Message + ")";
        }
    }
}
