using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceVoyage.Client.Services;
using AgenceVoyage.Shared.Reservations.Dtos;

namespace AgenceVoyage.Client.ViewModels;

/// <summary>Avis et notes après le voyage (écran 14).</summary>
public class AvisViewModel : ViewModelBase, IPage
{
    private readonly IReservationApi _api;

    private HistoriqueItem? _selection;
    private int _note = 5;
    private string _commentaire = string.Empty;
    private string _message = string.Empty;

    public AvisViewModel(IReservationApi api)
    {
        _api = api;
        EnvoyerCommand = new AsyncRelayCommand(EnvoyerAsync);
    }

    public IReadOnlyList<int> Notes { get; } = new[] { 1, 2, 3, 4, 5 };

    /// <summary>Voyages effectués qui attendent encore un avis.</summary>
    public ObservableCollection<HistoriqueItem> VoyagesANoter { get; } = new();

    /// <summary>Voyages déjà notés.</summary>
    public ObservableCollection<HistoriqueItem> AvisDonnes { get; } = new();

    public HistoriqueItem? Selection
    {
        get => _selection;
        set
        {
            if (SetProperty(ref _selection, value))
                OnPropertyChanged(nameof(AfficherFormulaire));
        }
    }

    public bool AfficherFormulaire => Selection is not null;

    public bool PasDeVoyageANoter => VoyagesANoter.Count == 0;
    public bool PasDAvis => AvisDonnes.Count == 0;

    public int Note { get => _note; set => SetProperty(ref _note, value); }
    public string Commentaire { get => _commentaire; set => SetProperty(ref _commentaire, value); }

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

    public ICommand EnvoyerCommand { get; }

    public async Task ChargerAsync()
    {
        try
        {
            var historique = await _api.ListerHistoriqueAsync();

            VoyagesANoter.Clear();
            AvisDonnes.Clear();

            foreach (var voyage in historique.Select(v => new HistoriqueItem(v)))
            {
                if (voyage.AvisDepose)
                    AvisDonnes.Add(voyage);
                else
                    VoyagesANoter.Add(voyage);
            }

            Selection = null;
            OnPropertyChanged(nameof(PasDeVoyageANoter));
            OnPropertyChanged(nameof(PasDAvis));
        }
        catch (Exception ex)
        {
            Message = "Impossible de joindre le serveur. Vérifiez qu'AgenceVoyage.Server est bien démarré. (" + ex.Message + ")";
        }
    }

    private async Task EnvoyerAsync()
    {
        if (Selection is null)
        {
            Message = "Choisissez d'abord le voyage à noter.";
            return;
        }

        try
        {
            var resultat = await _api.DeposerAvisAsync(new DeposerAvisDto
            {
                ReservationId = Selection.ReservationId,
                Note = Note,
                Commentaire = Commentaire
            });

            if (resultat.Succes)
            {
                Commentaire = string.Empty;
                Note = 5;
                await ChargerAsync();
            }

            Message = resultat.Message;
        }
        catch (Exception ex)
        {
            Message = "Impossible de joindre le serveur. (" + ex.Message + ")";
        }
    }
}
