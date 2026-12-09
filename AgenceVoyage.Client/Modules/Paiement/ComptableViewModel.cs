using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows.Input;
using AgenceVoyage.Client.ViewModels;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Paiements.Dtos;
using AgenceVoyage.Shared.Paiements.Enums;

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
    private LignePaiementVm? _paiementSelectionne;
    private int _modeChoisi;
    private string _numero = string.Empty;
    private string _montantRecu = string.Empty;
    private ResumeFinancesDto _resume = new();

    public ComptableViewModel(HttpFinancesApi api, int ongletInitial = 0)
    {
        _api = api;
        _ongletSelectionne = ongletInitial;

        ActualiserCommand = new AsyncRelayCommand(ChargerAsync);
        ValiderCommand = new AsyncRelayCommand(() => AgirAsync("valider"), () => RemboursementSelectionne?.PeutValider == true);
        RefuserCommand = new AsyncRelayCommand(() => AgirAsync("refuser"), () => RemboursementSelectionne?.PeutValider == true);
        VerserCommand = new AsyncRelayCommand(() => AgirAsync("verser"), () => RemboursementSelectionne?.PeutVerser == true);
        EncaisserCommand = new AsyncRelayCommand(EncaisserAsync, () => PaiementSelectionne?.PeutEncaisser == true);
        ImprimerCommand = new AsyncRelayCommand(ImprimerAsync, () => PaiementSelectionne?.PeutImprimer == true);
    }

    public ObservableCollection<LignePaiementVm> Paiements { get; } = new();
    public ObservableCollection<LigneRemboursementVm> Remboursements { get; } = new();

    public ICommand ActualiserCommand { get; }
    public ICommand ValiderCommand { get; }
    public ICommand RefuserCommand { get; }
    public ICommand VerserCommand { get; }
    public ICommand EncaisserCommand { get; }
    public ICommand ImprimerCommand { get; }

    /// <summary>Choix du mode, dans le même ordre que ModeEncaissement.</summary>
    public string[] ModesEncaissement { get; } = { "Espèces", "Mobile Money", "Carte bancaire" };

    /// <summary>0 = espèces, 1 = Mobile Money, 2 = carte.</summary>
    public int ModeChoisi
    {
        get => _modeChoisi;
        set
        {
            if (SetProperty(ref _modeChoisi, value))
            {
                OnPropertyChanged(nameof(EstEspeces));
                OnPropertyChanged(nameof(DemandeNumero));
                OnPropertyChanged(nameof(LibelleNumero));
            }
        }
    }

    public bool EstEspeces => ModeChoisi == 0;
    public bool DemandeNumero => ModeChoisi != 0;
    public string LibelleNumero => ModeChoisi == 2 ? "N° de carte (16 chiffres)" : "N° Mobile Money (9 chiffres)";

    /// <summary>Téléphone (Mobile Money) ou numéro de carte.</summary>
    public string Numero
    {
        get => _numero;
        set => SetProperty(ref _numero, value);
    }

    /// <summary>Espèces : somme donnée par le client (facultatif, pour la monnaie).</summary>
    public string MontantRecu
    {
        get => _montantRecu;
        set => SetProperty(ref _montantRecu, value);
    }

    public LignePaiementVm? PaiementSelectionne
    {
        get => _paiementSelectionne;
        set => SetProperty(ref _paiementSelectionne, value);
    }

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

    private async Task EncaisserAsync()
    {
        if (PaiementSelectionne is null)
            return;

        int? recu = null;
        if (EstEspeces && !string.IsNullOrWhiteSpace(MontantRecu))
        {
            if (!int.TryParse(MontantRecu.Replace(" ", string.Empty), out int valeur))
            {
                Message = "Montant reçu invalide : tapez un nombre (ex. 20000).";
                return;
            }
            recu = valeur;
        }

        try
        {
            int reservationId = PaiementSelectionne.ReservationId;
            var resultat = await _api.EncaisserAsync(reservationId, new EncaisserRequeteDto
            {
                Mode = (ModeEncaissement)ModeChoisi,
                Telephone = ModeChoisi == 1 ? Numero.Trim() : null,
                NumeroCarte = ModeChoisi == 2 ? Numero.Trim() : null,
                MontantRecuFcfa = recu
            });

            await ChargerAsync();
            Message = resultat.Message;

            if (resultat.Succes)
            {
                Numero = string.Empty;
                MontantRecu = string.Empty;
                PaiementSelectionne = Paiements.FirstOrDefault(p => p.ReservationId == reservationId);
            }
        }
        catch (Exception ex)
        {
            Message = ex.Message;
        }
    }

    private async Task ImprimerAsync()
    {
        if (PaiementSelectionne is null)
            return;

        try
        {
            byte[]? pdf = await _api.BilletsPdfAsync(PaiementSelectionne.ReservationId);
            if (pdf is null)
            {
                Message = "Aucun billet pour cette réservation : encaissez-la d'abord.";
                return;
            }

            // Enregistre le PDF dans le dossier temporaire puis l'ouvre avec le lecteur PDF de Windows
            string chemin = Path.Combine(Path.GetTempPath(), $"billets-{PaiementSelectionne.Reference}.pdf");
            await File.WriteAllBytesAsync(chemin, pdf);
            Process.Start(new ProcessStartInfo(chemin) { UseShellExecute = true });
            Message = "Billets ouverts : imprimez-les et remettez-les au client.";
        }
        catch (Exception ex)
        {
            Message = $"Impossible d'ouvrir les billets : {ex.Message}";
        }
    }

    internal static string Fcfa(int montant) => montant.ToString("N0", Francais) + " FCFA";
}

/// <summary>Une ligne de paiement, prête à afficher.</summary>
public class LignePaiementVm
{
    public LignePaiementVm(LignePaiementDto p)
    {
        ReservationId = p.ReservationId;
        Reference = p.ReferenceReservation;
        Montant = ComptableViewModel.Fcfa(p.MontantFcfa);
        Date = p.Date.ToString("dd/MM/yyyy HH:mm");
        Mode = p.Mode switch
        {
            ModeEncaissement.Especes => "Espèces",
            ModeEncaissement.MobileMoney => "Mobile Money",
            ModeEncaissement.Carte => "Carte",
            _ => "—"
        };
        Statut = p.Statut switch
        {
            StatutPaiement.Reussi => "Réussi",
            StatutPaiement.Echoue => "Échoué",
            _ => "En attente"
        };
        Detail = p.Message;
        RefOperateur = p.RefOperateur ?? "—";
        PeutEncaisser = p.Statut == StatutPaiement.EnAttente;
        PeutImprimer = p.Statut == StatutPaiement.Reussi;
    }

    public int ReservationId { get; }
    public bool PeutEncaisser { get; }
    public bool PeutImprimer { get; }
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
