using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceVoyage.Client.ViewModels;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Paiements.Dtos;

namespace AgenceVoyage.Client.Modules.Paiement;

/// <summary>
/// Écran du contrôleur : liste des billets, validation par QR code ou par numéro,
/// et affichage du QR code du billet sélectionné.
/// </summary>
public class ControleViewModel : ViewModelBase, IPage
{
    private readonly HttpFinancesApi _api;

    private string _saisie = string.Empty;
    private string _resultat = string.Empty;
    private bool _resultatAccepte;
    private LigneBilletVm? _billetSelectionne;
    private byte[]? _imageQr;

    public ControleViewModel(HttpFinancesApi api)
    {
        _api = api;
        ActualiserCommand = new AsyncRelayCommand(ChargerAsync);
        ValiderCommand = new AsyncRelayCommand(ValiderAsync, () => !string.IsNullOrWhiteSpace(Saisie));
    }

    public ObservableCollection<LigneBilletVm> Billets { get; } = new();

    public ICommand ActualiserCommand { get; }
    public ICommand ValiderCommand { get; }

    /// <summary>Texte scanné (QR code) ou numéro tapé à la main.</summary>
    public string Saisie
    {
        get => _saisie;
        set => SetProperty(ref _saisie, value);
    }

    public LigneBilletVm? BilletSelectionne
    {
        get => _billetSelectionne;
        set
        {
            if (SetProperty(ref _billetSelectionne, value) && value is not null)
            {
                // Pour la démonstration (sans webcam), on remplit la saisie avec le QR code du billet
                Saisie = value.CodeQr;
                _ = ChargerImageAsync(value.Numero);
            }
        }
    }

    /// <summary>Image PNG du QR code du billet sélectionné (l'écran l'affiche directement).</summary>
    public byte[]? ImageQr
    {
        get => _imageQr;
        private set
        {
            if (SetProperty(ref _imageQr, value))
                OnPropertyChanged(nameof(AImageQr));
        }
    }

    public bool AImageQr => ImageQr is not null;

    public string Resultat
    {
        get => _resultat;
        private set
        {
            if (SetProperty(ref _resultat, value))
            {
                OnPropertyChanged(nameof(AResultat));
                OnPropertyChanged(nameof(ResultatRefuse));
                OnPropertyChanged(nameof(ResultatOk));
            }
        }
    }

    public bool AResultat => !string.IsNullOrEmpty(Resultat);

    /// <summary>Vrai = bandeau vert (accepté), faux = bandeau rouge (refusé).</summary>
    public bool ResultatAccepte
    {
        get => _resultatAccepte;
        private set
        {
            if (SetProperty(ref _resultatAccepte, value))
            {
                OnPropertyChanged(nameof(ResultatRefuse));
                OnPropertyChanged(nameof(ResultatOk));
            }
        }
    }

    public bool ResultatOk => AResultat && ResultatAccepte;
    public bool ResultatRefuse => AResultat && !ResultatAccepte;

    public async Task ChargerAsync()
    {
        try
        {
            var billets = await _api.BilletsAsync();
            Billets.Clear();
            foreach (var b in billets)
                Billets.Add(new LigneBilletVm(b));

            if (billets.Count == 0)
            {
                ResultatAccepte = false;
                Resultat = "Aucun billet pour l'instant : un client doit réserver et payer, puis actualisez.";
            }
        }
        catch (Exception ex)
        {
            ResultatAccepte = false;
            Resultat = $"Impossible de charger les billets : {ex.Message}";
        }
    }

    private async Task ValiderAsync()
    {
        try
        {
            var reponse = await _api.ValiderBilletAsync(new ValiderBilletRequeteDto { CodeOuNumero = Saisie });
            ResultatAccepte = reponse.Accepte;
            Resultat = (reponse.Accepte ? "✔ ACCEPTÉ — " : "✖ REFUSÉ — ") + reponse.Message;
            Saisie = string.Empty;
            ImageQr = null;

            // Recharge la liste pour voir le nouveau statut (Embarqué)
            await ChargerAsync();
        }
        catch (Exception ex)
        {
            ResultatAccepte = false;
            Resultat = ex.Message;
        }
    }

    private async Task ChargerImageAsync(string numero)
    {
        try
        {
            ImageQr = await _api.ImageQrAsync(numero);
        }
        catch
        {
            ImageQr = null;
        }
    }
}

/// <summary>Un billet, prêt à afficher dans la liste du contrôleur.</summary>
public class LigneBilletVm
{
    public LigneBilletVm(BilletDto b)
    {
        Numero = b.Numero;
        CodeQr = b.CodeQr;
        Passager = b.NomPassager;
        Trajet = b.Trajet;
        Depart = b.DateDepart.ToString("dd/MM/yyyy HH:mm");
        Siege = b.NumeroSiege is int n ? $"Siège {n}" : "Sans siège";
        Statut = b.Statut switch
        {
            StatutBillet.Valide => "Valide",
            StatutBillet.Embarque => $"Embarqué ({b.ValideLe:HH:mm})",
            StatutBillet.Absent => "Absent",
            StatutBillet.Annule => "Annulé",
            _ => b.Statut.ToString()
        };
    }

    public string Numero { get; }
    public string CodeQr { get; }
    public string Passager { get; }
    public string Trajet { get; }
    public string Depart { get; }
    public string Siege { get; }
    public string Statut { get; }
}
