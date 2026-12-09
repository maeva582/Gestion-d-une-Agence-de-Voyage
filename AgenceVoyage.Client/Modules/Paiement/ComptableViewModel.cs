using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using AgenceVoyage.Client.ViewModels;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Paiements.Dtos;

namespace AgenceVoyage.Client.Modules.Paiement;

/// <summary>
/// Écran du comptable : totaux, liste des paiements et des remboursements.
/// Le comptable valide, refuse ou verse les remboursements
/// (au-delà de 50 000 FCFA, seul l'administrateur peut valider ou refuser).
/// </summary>
public class ComptableViewModel : ViewModelBase, IPage
{
    private static readonly CultureInfo Francais = new("fr-FR");

    private readonly HttpFinancesApi _api;
    private string _message = string.Empty;
    private int _ongletSelectionne;
    private LigneRemboursementVm? _remboursementSelectionne;
    private ResumeFinancesDto _resume = new();

    public ComptableViewModel(HttpFinancesApi api, int ongletInitial = 0)
    {
        _api = api;
        _ongletSelectionne = ongletInitial;

        ActualiserCommand = new AsyncRelayCommand(ChargerAsync);
        ValiderCommand = new AsyncRelayCommand(() => AgirAsync("valider"), () => RemboursementSelectionne?.PeutValider == true);
        RefuserCommand = new AsyncRelayCommand(() => AgirAsync("refuser"), () => RemboursementSelectionne?.PeutValider == true);
        VerserCommand = new AsyncRelayCommand(() => AgirAsync("verser"), () => RemboursementSelectionne?.PeutVerser == true);
    }

    public ObservableCollection<LignePaiementVm> Paiements { get; } = new();
    public ObservableCollection<LigneRemboursementVm> Remboursements { get; } = new();

    public ICommand ActualiserCommand { get; }
    public ICommand ValiderCommand { get; }
    public ICommand RefuserCommand { get; }
    public ICommand VerserCommand { get; }

    /// <summary>0 = onglet Paiements, 1 = onglet Remboursements.</summary>
    public int OngletSelectionne
    {
        get => _ongletSelectionne;
        set => SetProperty(ref _ongletSelectionne, value);
    }

    public LigneRemboursementVm? RemboursementSelectionne
    {
        get => _remboursementSelectionne;
        set => SetProperty(ref _remboursementSelectionne, value);
    }

    public string TotalEncaisse => Fcfa(_resume.TotalEncaisseFcfa);
    public string TotalRembourse => Fcfa(_resume.TotalRembourseFcfa);
    public string PaiementsEnAttente => _resume.PaiementsEnAttente.ToString();
    public string RemboursementsAValider => _resume.RemboursementsAValider.ToString();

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
            _resume = await _api.ResumeAsync();
            var paiements = await _api.PaiementsAsync();
            var remboursements = await _api.RemboursementsAsync();

            Paiements.Clear();
            foreach (var p in paiements)
                Paiements.Add(new LignePaiementVm(p));

            Remboursements.Clear();
            foreach (var r in remboursements)
                Remboursements.Add(new LigneRemboursementVm(r));

            OnPropertyChanged(nameof(TotalEncaisse));
            OnPropertyChanged(nameof(TotalRembourse));
            OnPropertyChanged(nameof(PaiementsEnAttente));
            OnPropertyChanged(nameof(RemboursementsAValider));

            if (paiements.Count == 0 && remboursements.Count == 0)
                Message = "Aucun paiement pour l'instant : créez une réservation avec un compte client, puis actualisez.";
        }
        catch (Exception ex)
        {
            Message = $"Impossible de charger les finances : {ex.Message}";
        }
    }

    private async Task AgirAsync(string action)
    {
        if (RemboursementSelectionne is null)
            return;

        try
        {
            var resultat = await _api.ActionRemboursementAsync(RemboursementSelectionne.Id, action);
            await ChargerAsync();
            Message = resultat.Message;
        }
        catch (Exception ex)
        {
            Message = ex.Message;
        }
    }

    internal static string Fcfa(int montant) => montant.ToString("N0", Francais) + " FCFA";
}

/// <summary>Une ligne de paiement, prête à afficher.</summary>
public class LignePaiementVm
{
    public LignePaiementVm(LignePaiementDto p)
    {
        Reference = p.ReferenceReservation;
        Montant = ComptableViewModel.Fcfa(p.MontantFcfa);
        Date = p.Date.ToString("dd/MM/yyyy HH:mm");
        Mode = p.Mode == ModePaiement.Carte ? "Carte" : "Mobile Money";
        Statut = p.Statut switch
        {
            StatutPaiement.Reussi => "Réussi",
            StatutPaiement.Echoue => "Échoué",
            _ => "En attente"
        };
        Detail = p.Message;
        RefOperateur = p.RefOperateur ?? "—";
    }

    public string Reference { get; }
    public string Montant { get; }
    public string Date { get; }
    public string Mode { get; }
    public string Statut { get; }
    public string Detail { get; }
    public string RefOperateur { get; }
}

/// <summary>Une ligne de remboursement, prête à afficher.</summary>
public class LigneRemboursementVm
{
    public LigneRemboursementVm(LigneRemboursementDto r)
    {
        Id = r.Id;
        Reference = r.ReferenceReservation;
        Montant = ComptableViewModel.Fcfa(r.MontantFcfa);
        Date = r.Date.ToString("dd/MM/yyyy HH:mm");
        Motif = r.Motif;
        Statut = r.Statut switch
        {
            StatutRemboursement.EnAttente => r.NecessiteValidationAdmin ? "À valider (administrateur)" : "À valider",
            StatutRemboursement.Valide => "Validé, à verser",
            StatutRemboursement.Effectue => "Versé",
            StatutRemboursement.Refuse => "Refusé",
            _ => r.Statut.ToString()
        };
        PeutValider = r.Statut == StatutRemboursement.EnAttente;
        PeutVerser = r.Statut == StatutRemboursement.Valide;
    }

    public Guid Id { get; }
    public string Reference { get; }
    public string Montant { get; }
    public string Date { get; }
    public string Motif { get; }
    public string Statut { get; }
    public bool PeutValider { get; }
    public bool PeutVerser { get; }
}
