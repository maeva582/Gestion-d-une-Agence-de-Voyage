using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceVoyage.Client.Helpers;
using AgenceVoyage.Client.Services;
using AgenceVoyage.Shared.Reservations.Dtos;

namespace AgenceVoyage.Client.ViewModels;

/// <summary>Mes réservations : liste, détails, statut, annulation avec montant remboursable, modification des sièges (écrans 9 à 11).</summary>
public class MesReservationsViewModel : ViewModelBase, IPage
{
    private readonly IReservationApi _api;

    private ReservationItem? _selection;
    private string _message = string.Empty;
    private bool _annulationEnCours;
    private string _apercuAnnulationTexte = string.Empty;
    private string _nouveauxSiegesTexte = string.Empty;

    public MesReservationsViewModel(IReservationApi api)
    {
        _api = api;

        ActualiserCommand = new AsyncRelayCommand(ChargerAsync);
        DemanderAnnulationCommand = new AsyncRelayCommand(DemanderAnnulationAsync);
        ConfirmerAnnulationCommand = new AsyncRelayCommand(ConfirmerAnnulationAsync);
        RetourAnnulationCommand = new RelayCommand(() => AnnulationEnCours = false);
        ModifierSiegesCommand = new AsyncRelayCommand(ModifierSiegesAsync);
        PayerCommand = new AsyncRelayCommand(PayerAsync);
    }

    public ObservableCollection<ReservationItem> Reservations { get; } = new();

    public ReservationItem? Selection
    {
        get => _selection;
        set
        {
            if (SetProperty(ref _selection, value))
            {
                AnnulationEnCours = false;
                NouveauxSiegesTexte = string.Empty;
                OnPropertyChanged(nameof(AfficherDetails));
                OnPropertyChanged(nameof(AucuneSelection));
            }
        }
    }

    public bool AfficherDetails => Selection is not null;
    public bool AucuneSelection => Selection is null;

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

    public bool AnnulationEnCours
    {
        get => _annulationEnCours;
        private set
        {
            if (SetProperty(ref _annulationEnCours, value))
                OnPropertyChanged(nameof(AnnulationNonDemandee));
        }
    }

    public bool AnnulationNonDemandee => !AnnulationEnCours;

    public string ApercuAnnulationTexte
    {
        get => _apercuAnnulationTexte;
        private set => SetProperty(ref _apercuAnnulationTexte, value);
    }

    public string NouveauxSiegesTexte
    {
        get => _nouveauxSiegesTexte;
        set => SetProperty(ref _nouveauxSiegesTexte, value);
    }

    public ICommand ActualiserCommand { get; }
    public ICommand DemanderAnnulationCommand { get; }
    public ICommand ConfirmerAnnulationCommand { get; }
    public ICommand RetourAnnulationCommand { get; }
    public ICommand ModifierSiegesCommand { get; }
    public ICommand PayerCommand { get; }

    public async Task ChargerAsync()
    {
        int? idSelectionne = Selection?.Id;

        try
        {
            var reservations = await _api.ListerReservationsAsync();

            Reservations.Clear();
            foreach (var reservation in reservations)
                Reservations.Add(new ReservationItem(reservation));

            Selection = Reservations.FirstOrDefault(r => r.Id == idSelectionne);
        }
        catch (Exception ex)
        {
            Message = MessageServeur(ex);
        }
    }

    private async Task DemanderAnnulationAsync()
    {
        if (Selection is null)
            return;

        try
        {
            var apercu = await _api.ApercuAnnulationAsync(Selection.Id);

            if (!apercu.AnnulationPossible)
            {
                Message = apercu.Message;
                return;
            }

            Message = string.Empty;
            ApercuAnnulationTexte = apercu.Message;
            AnnulationEnCours = true;
        }
        catch (Exception ex)
        {
            Message = MessageServeur(ex);
        }
    }

    private async Task ConfirmerAnnulationAsync()
    {
        if (Selection is null)
            return;

        try
        {
            var resultat = await _api.AnnulerAsync(Selection.Id);

            Message = resultat.Succes && resultat.MontantRemboursableFcfa > 0
                ? $"Réservation annulée. Montant remboursable : {Formats.Fcfa(resultat.MontantRemboursableFcfa)} (le remboursement est traité par le module de paiement)."
                : resultat.Succes
                    ? "Réservation annulée."
                    : resultat.Message;

            AnnulationEnCours = false;
            await ChargerAsync();
        }
        catch (Exception ex)
        {
            Message = MessageServeur(ex);
        }
    }

    private async Task ModifierSiegesAsync()
    {
        if (Selection is null)
            return;

        var numeros = new List<int>();

        foreach (string morceau in NouveauxSiegesTexte.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (!int.TryParse(morceau, out int numero))
            {
                Message = "Saisissez les numéros de siège séparés par des virgules, par exemple : 12, 13.";
                return;
            }

            numeros.Add(numero);
        }

        try
        {
            var resultat = await _api.ModifierSiegesAsync(Selection.Id, new ModifierSiegesDto { SiegeIds = numeros });

            Message = resultat.Message;

            if (resultat.Succes)
                await ChargerAsync();
        }
        catch (Exception ex)
        {
            Message = MessageServeur(ex);
        }
    }

    /// <summary>Simule la réussite du paiement (en production, c'est le module D qui prévient le serveur).</summary>
    private async Task PayerAsync()
    {
        if (Selection is null)
            return;

        try
        {
            var resultat = await _api.SimulerPaiementAsync(Selection.Id);

            Message = resultat.Message;
            await ChargerAsync();
        }
        catch (Exception ex)
        {
            Message = MessageServeur(ex);
        }
    }

    private static string MessageServeur(Exception ex) =>
        "Impossible de joindre le serveur. Vérifiez qu'AgenceVoyage.Server est bien démarré. (" + ex.Message + ")";
}
