using AgenceVoyage.Shared;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Threading;
using AgenceVoyage.Client.Helpers;
using AgenceVoyage.Client.Services;
using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Client.ViewModels;

/// <summary>
/// Page « Réserver un voyage » : recherche, résultats, plan des sièges, passagers, bagages,
/// récapitulatif du prix, confirmation et attente du paiement (écrans 1 à 8).
/// </summary>
public class ReserverViewModel : ViewModelBase, IPage
{
    private readonly IReservationApi _api;
    private readonly DispatcherTimer _delaiRecalcul;
    private readonly DispatcherTimer _compteARebours;
    private readonly List<SeatItem> _selection = new();

    // Recherche
    private string _villeDepart = "Yaoundé";
    private string _villeArrivee = "Douala";
    private DateTime? _date = DateTime.Today.AddDays(1);
    private int _nombrePassagers = 1;
    private string _typeBusChoisi = "Tous";
    private string _messageRecherche = string.Empty;

    // Réservation en cours
    private DepartCardItem? _departChoisi;
    private string _messageSieges = string.Empty;
    private string _codePromo = string.Empty;
    private PassagerFrequentDto? _frequentChoisi;
    private string _recapInfo = "Renseignez les passagers pour voir le prix.";
    private string _totalTexte = Formats.Fcfa(0);
    private string _erreursReservation = string.Empty;

    // Confirmation
    private ReservationDto? _reservationCreee;
    private bool _paiementEffectue;
    private string _messagePaiement = string.Empty;
    private string _tempsRestantTexte = string.Empty;

    public ReserverViewModel(IReservationApi api)
    {
        _api = api;

        // Le prix est recalculé 0,5 s après la dernière modification (pas à chaque lettre tapée)
        _delaiRecalcul = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _delaiRecalcul.Tick += async (_, _) =>
        {
            _delaiRecalcul.Stop();
            await RecalculerPrixAsync();
        };

        _compteARebours = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _compteARebours.Tick += (_, _) => MettreAJourCompteARebours();

        RechercherCommand = new AsyncRelayCommand(RechercherAsync);
        ChoisirDepartCommand = new AsyncRelayCommand(p => ChoisirDepartAsync((DepartCardItem)p!));
        ListeAttenteCommand = new AsyncRelayCommand(p => InscrireListeAttenteAsync((DepartCardItem)p!));
        ChoisirSiegeCommand = new RelayCommand(p => ChoisirSiege((SeatItem)p!));
        AjouterPassagerCommand = new RelayCommand(() => AjouterPassager());
        SupprimerPassagerCommand = new RelayCommand(p => SupprimerPassager((PassagerItem)p!));
        AjouterFrequentCommand = new RelayCommand(AjouterFrequentChoisi);
        EnregistrerFrequentCommand = new AsyncRelayCommand(p => EnregistrerFrequentAsync((PassagerItem)p!));
        ConfirmerCommand = new AsyncRelayCommand(ConfirmerAsync);
        PayerCommand = new AsyncRelayCommand(SimulerPaiementAsync);
        NouvelleReservationCommand = new RelayCommand(NouvelleReservation);
    }

    // ------------------------------------------------------------------
    // Données affichées
    // ------------------------------------------------------------------

    public IReadOnlyList<string> VillesDisponibles { get; } = new[] { "Yaoundé", "Douala", "Ngaoundéré" };
    public IReadOnlyList<int> NombresPassagers { get; } = Enumerable.Range(1, 20).ToList();
    public IReadOnlyList<string> TypesBus { get; } = new[] { "Tous", "Classique", "VIP" };

    public ObservableCollection<DepartCardItem> Departs { get; } = new();
    public ObservableCollection<SeatItem> Sieges { get; } = new();
    public ObservableCollection<PassagerItem> Passagers { get; } = new();
    public ObservableCollection<PassagerFrequentDto> PassagersFrequents { get; } = new();
    public ObservableCollection<string> RecapLignes { get; } = new();

    // Recherche
    public string VilleDepart { get => _villeDepart; set => SetProperty(ref _villeDepart, value); }
    public string VilleArrivee { get => _villeArrivee; set => SetProperty(ref _villeArrivee, value); }
    public DateTime? Date { get => _date; set => SetProperty(ref _date, value); }
    public int NombrePassagers { get => _nombrePassagers; set => SetProperty(ref _nombrePassagers, value); }
    public string TypeBusChoisi { get => _typeBusChoisi; set => SetProperty(ref _typeBusChoisi, value); }

    public string MessageRecherche
    {
        get => _messageRecherche;
        private set
        {
            if (SetProperty(ref _messageRecherche, value))
                OnPropertyChanged(nameof(AMessageRecherche));
        }
    }

    public bool AMessageRecherche => !string.IsNullOrEmpty(MessageRecherche);

    // Départ choisi
    public DepartCardItem? DepartChoisi
    {
        get => _departChoisi;
        private set
        {
            if (SetProperty(ref _departChoisi, value))
            {
                OnPropertyChanged(nameof(AfficherFormulaire));
                OnPropertyChanged(nameof(TrajetTexte));
                OnPropertyChanged(nameof(DateDepartTexte));
                OnPropertyChanged(nameof(HeureDepartTexte));
                OnPropertyChanged(nameof(TypeBusTexte));
            }
        }
    }

    public string TrajetTexte => DepartChoisi?.Titre ?? string.Empty;
    public string DateDepartTexte => DepartChoisi is null ? string.Empty : Formats.Date(DepartChoisi.Depart.DateHeureDepart);
    public string HeureDepartTexte => DepartChoisi is null ? string.Empty : Formats.Heure(DepartChoisi.Depart.DateHeureDepart);
    public string TypeBusTexte => DepartChoisi is null ? string.Empty : Formats.LibelleTypeBus(DepartChoisi.Depart.TypeDeBus);

    public bool AfficherFormulaire => DepartChoisi is not null && ReservationCreee is null;
    public bool AfficherConfirmation => ReservationCreee is not null;

    // Sièges
    public string MessageSieges { get => _messageSieges; private set => SetProperty(ref _messageSieges, value); }
    public int NombreSiegesRequis => Passagers.Count(p => p.NecessiteSiege);

    public string ResumeSieges =>
        $"{_selection.Count} siège(s) choisi(s) sur {NombreSiegesRequis} nécessaire(s)";

    // Passagers fréquents
    public PassagerFrequentDto? FrequentChoisi { get => _frequentChoisi; set => SetProperty(ref _frequentChoisi, value); }

    // Récapitulatif
    public string CodePromo
    {
        get => _codePromo;
        set
        {
            if (SetProperty(ref _codePromo, value))
                PlanifierRecalcul();
        }
    }

    public string RecapInfo { get => _recapInfo; private set => SetProperty(ref _recapInfo, value); }
    public string TotalTexte { get => _totalTexte; private set => SetProperty(ref _totalTexte, value); }

    public string ErreursReservation
    {
        get => _erreursReservation;
        private set
        {
            if (SetProperty(ref _erreursReservation, value))
                OnPropertyChanged(nameof(AErreursReservation));
        }
    }

    public bool AErreursReservation => !string.IsNullOrEmpty(ErreursReservation);

    // Confirmation
    public ReservationDto? ReservationCreee
    {
        get => _reservationCreee;
        private set
        {
            if (SetProperty(ref _reservationCreee, value))
            {
                OnPropertyChanged(nameof(AfficherFormulaire));
                OnPropertyChanged(nameof(AfficherConfirmation));
                OnPropertyChanged(nameof(ReferenceTexte));
                OnPropertyChanged(nameof(TotalReservationTexte));
            }
        }
    }

    public string ReferenceTexte => ReservationCreee is null ? string.Empty : $"Référence : {ReservationCreee.Reference}";
    public string TotalReservationTexte => ReservationCreee is null ? string.Empty : $"Montant à payer : {Formats.Fcfa(ReservationCreee.MontantTotalFcfa)}";

    public bool PaiementEffectue
    {
        get => _paiementEffectue;
        private set
        {
            if (SetProperty(ref _paiementEffectue, value))
                OnPropertyChanged(nameof(PaiementEnAttente));
        }
    }

    public bool PaiementEnAttente => !PaiementEffectue;
    public string MessagePaiement { get => _messagePaiement; private set => SetProperty(ref _messagePaiement, value); }
    public string TempsRestantTexte { get => _tempsRestantTexte; private set => SetProperty(ref _tempsRestantTexte, value); }

    // ------------------------------------------------------------------
    // Commandes
    // ------------------------------------------------------------------

    public ICommand RechercherCommand { get; }
    public ICommand ChoisirDepartCommand { get; }
    public ICommand ListeAttenteCommand { get; }
    public ICommand ChoisirSiegeCommand { get; }
    public ICommand AjouterPassagerCommand { get; }
    public ICommand SupprimerPassagerCommand { get; }
    public ICommand AjouterFrequentCommand { get; }
    public ICommand EnregistrerFrequentCommand { get; }
    public ICommand ConfirmerCommand { get; }
    public ICommand PayerCommand { get; }
    public ICommand NouvelleReservationCommand { get; }

    // ------------------------------------------------------------------
    // Chargement
    // ------------------------------------------------------------------

    public async Task ChargerAsync()
    {
        try
        {
            await ChargerFrequentsAsync();
        }
        catch (Exception ex)
        {
            MessageRecherche = MessageServeur(ex);
        }
    }

    private async Task ChargerFrequentsAsync()
    {
        var frequents = await _api.ListerPassagersFrequentsAsync();

        PassagersFrequents.Clear();
        foreach (var passager in frequents)
            PassagersFrequents.Add(passager);
    }

    // ------------------------------------------------------------------
    // Recherche et résultats (écrans 1 à 3)
    // ------------------------------------------------------------------

    private async Task RechercherAsync()
    {
        MessageRecherche = string.Empty;

        if (Date is null)
        {
            MessageRecherche = "Choisissez la date du voyage.";
            return;
        }

        TypeBus? type = TypeBusChoisi switch
        {
            "Classique" => TypeBus.Classique,
            "VIP" => TypeBus.Vip,
            _ => null
        };

        var critere = new CritereRechercheDto
        {
            VilleDepart = VilleDepart,
            VilleArrivee = VilleArrivee,
            Date = DateOnly.FromDateTime(Date.Value),
            NombrePlaces = NombrePassagers,
            TypeDeBus = type
        };

        try
        {
            var resultat = await _api.RechercherAsync(critere);

            Departs.Clear();

            if (!resultat.EstValide)
            {
                MessageRecherche = string.Join(Environment.NewLine, resultat.Erreurs);
                return;
            }

            foreach (var depart in resultat.Departs)
                Departs.Add(new DepartCardItem(depart));

            if (Departs.Count == 0)
                MessageRecherche = "Aucun départ trouvé pour ces critères. Essayez une autre date ou un autre type de bus.";
        }
        catch (Exception ex)
        {
            MessageRecherche = MessageServeur(ex);
        }
    }

    private async Task InscrireListeAttenteAsync(DepartCardItem depart)
    {
        try
        {
            var resultat = await _api.InscrireListeAttenteAsync(new InscriptionListeAttenteDto
            {
                DepartId = depart.Depart.Id,
                NombrePlaces = NombrePassagers
            });

            MessageRecherche = resultat.Message;
        }
        catch (Exception ex)
        {
            MessageRecherche = MessageServeur(ex);
        }
    }

    // ------------------------------------------------------------------
    // Choix du départ, sièges, passagers (écrans 4 à 6)
    // ------------------------------------------------------------------

    private async Task ChoisirDepartAsync(DepartCardItem depart)
    {
        ReinitialiserReservation();
        DepartChoisi = depart;

        foreach (var passager in Passagers.ToList())
            DetacherPassager(passager);
        Passagers.Clear();

        for (int i = 0; i < NombrePassagers; i++)
            AjouterPassager();

        await ChargerSiegesAsync();
        PlanifierRecalcul();
    }

    private async Task ChargerSiegesAsync()
    {
        if (DepartChoisi is null)
            return;

        try
        {
            var plan = await _api.ObtenirSiegesAsync(DepartChoisi.Depart.Id);

            _selection.Clear();
            Sieges.Clear();

            foreach (var siege in plan.OrderBy(s => s.Numero))
                Sieges.Add(new SeatItem(siege));

            AttribuerSieges();
        }
        catch (Exception ex)
        {
            MessageSieges = MessageServeur(ex);
        }
    }

    private void ChoisirSiege(SeatItem siege)
    {
        if (siege.IsSelected)
        {
            siege.IsSelected = false;
            _selection.Remove(siege);
        }
        else if (siege.Etat != EtatSiege.Libre)
        {
            MessageSieges = "Ce siège n'est pas disponible.";
            return;
        }
        else if (_selection.Count >= NombreSiegesRequis)
        {
            MessageSieges = $"Vous avez déjà choisi {NombreSiegesRequis} siège(s) pour vos passagers. Ajoutez un passager ou décochez un siège.";
            return;
        }
        else
        {
            siege.IsSelected = true;
            _selection.Add(siege);
        }

        MessageSieges = string.Empty;
        AttribuerSieges();
        PlanifierRecalcul();
    }

    /// <summary>Les sièges choisis sont attribués aux passagers dans l'ordre de la liste (les bébés n'ont pas de siège).</summary>
    private void AttribuerSieges()
    {
        // Si on a plus de sièges que de passagers qui en ont besoin, on retire les derniers choisis
        while (_selection.Count > NombreSiegesRequis)
        {
            var dernier = _selection[^1];
            dernier.IsSelected = false;
            _selection.RemoveAt(_selection.Count - 1);
        }

        int indice = 0;

        foreach (var passager in Passagers)
        {
            if (passager.NecessiteSiege && indice < _selection.Count)
                passager.AttribuerSiege(_selection[indice++]);
            else
                passager.AttribuerSiege(null);
        }

        OnPropertyChanged(nameof(NombreSiegesRequis));
        OnPropertyChanged(nameof(ResumeSieges));
    }

    private void AjouterPassager(PassagerFrequentDto? frequent = null)
    {
        if (Passagers.Count >= 20)
        {
            ErreursReservation = "Vous ne pouvez pas réserver pour plus de 20 passagers à la fois.";
            return;
        }

        var passager = new PassagerItem();

        if (frequent is not null)
        {
            passager.Nom = frequent.Nom;
            passager.Prenom = frequent.Prenom;
            passager.AgeTexte = frequent.Age.ToString();
        }

        passager.Modifie += OnPassagerModifie;
        Passagers.Add(passager);

        AttribuerSieges();
        PlanifierRecalcul();
    }

    private void SupprimerPassager(PassagerItem passager)
    {
        if (Passagers.Count <= 1)
        {
            ErreursReservation = "Il faut au moins un passager.";
            return;
        }

        DetacherPassager(passager);
        Passagers.Remove(passager);

        AttribuerSieges();
        PlanifierRecalcul();
    }

    private void DetacherPassager(PassagerItem passager) => passager.Modifie -= OnPassagerModifie;

    private void OnPassagerModifie(object? sender, EventArgs e)
    {
        AttribuerSieges();
        PlanifierRecalcul();
    }

    // ------------------------------------------------------------------
    // Passagers fréquents
    // ------------------------------------------------------------------

    private void AjouterFrequentChoisi()
    {
        if (FrequentChoisi is null)
            return;

        // On remplit le premier passager encore vide, sinon on en ajoute un
        var vide = Passagers.FirstOrDefault(p =>
            string.IsNullOrWhiteSpace(p.Nom) && string.IsNullOrWhiteSpace(p.Prenom) && string.IsNullOrWhiteSpace(p.AgeTexte));

        if (vide is null)
        {
            AjouterPassager(FrequentChoisi);
            return;
        }

        vide.Nom = FrequentChoisi.Nom;
        vide.Prenom = FrequentChoisi.Prenom;
        vide.AgeTexte = FrequentChoisi.Age.ToString();
    }

    private async Task EnregistrerFrequentAsync(PassagerItem passager)
    {
        ErreursReservation = string.Empty;

        if (passager.Age is not int age)
        {
            ErreursReservation = "Renseignez un âge valide avant d'enregistrer ce passager.";
            return;
        }

        try
        {
            var resultat = await _api.AjouterPassagerFrequentAsync(new AjouterPassagerFrequentDto
            {
                Nom = passager.Nom,
                Prenom = passager.Prenom,
                Age = age
            });

            ErreursReservation = resultat.Succes ? string.Empty : resultat.Message;

            if (resultat.Succes)
                await ChargerFrequentsAsync();
        }
        catch (Exception ex)
        {
            ErreursReservation = MessageServeur(ex);
        }
    }

    // ------------------------------------------------------------------
    // Récapitulatif et calcul du prix (écran 7)
    // ------------------------------------------------------------------

    private void PlanifierRecalcul()
    {
        _delaiRecalcul.Stop();
        _delaiRecalcul.Start();
    }

    private CreerReservationDto ConstruireDemande() => new()
    {
        DepartId = DepartChoisi!.Depart.Id,
        CodePromo = string.IsNullOrWhiteSpace(CodePromo) ? null : CodePromo.Trim(),
        Passagers = Passagers.Select(p => new PassagerDemandeDto
        {
            Nom = p.Nom,
            Prenom = p.Prenom,
            Age = p.Age ?? -1,
            BagageCabine = p.BagageCabine,
            BagageSoute = p.BagageSoute,
            PoidsSouteKg = p.PoidsSouteKg,
            SiegeId = p.SiegeId
        }).ToList()
    };

    private async Task RecalculerPrixAsync()
    {
        if (DepartChoisi is null || ReservationCreee is not null)
            return;

        if (Passagers.Any(p => p.Age is null))
        {
            EffacerRecap("Renseignez l'âge de chaque passager pour voir le prix.");
            return;
        }

        try
        {
            var apercu = await _api.ApercuPrixAsync(ConstruireDemande());

            if (!apercu.Succes)
            {
                EffacerRecap(apercu.Erreurs.FirstOrDefault() ?? "Vérifiez les informations des passagers.");
                return;
            }

            AfficherRecap(apercu.Prix!);
        }
        catch (Exception ex)
        {
            EffacerRecap(MessageServeur(ex));
        }
    }

    private void EffacerRecap(string information)
    {
        RecapLignes.Clear();
        TotalTexte = Formats.Fcfa(0);
        RecapInfo = information;
    }

    private void AfficherRecap(ResultatPrixDto prix)
    {
        RecapLignes.Clear();

        foreach (var groupe in prix.Lignes.GroupBy(l => l.Categorie).OrderBy(g => g.Key))
        {
            int sousTotal = groupe.Sum(l => l.TarifFcfa);
            string montant = sousTotal == 0 ? "gratuit" : Formats.Fcfa(sousTotal);
            RecapLignes.Add($"{groupe.Count()} × {Formats.LibelleCategorie(groupe.Key)} : {montant}");
        }

        if (prix.MontantRemiseFcfa > 0)
        {
            string origine = prix.TypeRemise == TypeRemise.Groupe ? "groupe" : "code promo";
            RecapLignes.Add($"Remise {origine} ({prix.PourcentageRemise} %) : -{Formats.Fcfa(prix.MontantRemiseFcfa)}");
        }

        if (prix.TotalSupplementsFcfa > 0)
        {
            int kg = prix.Lignes.Sum(l => l.KgSupplementaires);
            RecapLignes.Add($"Supplément bagages ({kg} kg en plus) : {Formats.Fcfa(prix.TotalSupplementsFcfa)}");
        }

        TotalTexte = Formats.Fcfa(prix.TotalFcfa);
        RecapInfo = string.Empty;
    }

    // ------------------------------------------------------------------
    // Confirmation et paiement (écran 8)
    // ------------------------------------------------------------------

    private async Task ConfirmerAsync()
    {
        ErreursReservation = string.Empty;

        if (DepartChoisi is null)
            return;

        try
        {
            var resultat = await _api.CreerReservationAsync(ConstruireDemande());

            if (!resultat.Succes)
            {
                ErreursReservation = string.Join(Environment.NewLine, resultat.Erreurs);

                // Un siège a peut-être été pris entre-temps : on recharge le plan
                await ChargerSiegesAsync();
                return;
            }

            _delaiRecalcul.Stop();
            ReservationCreee = resultat.Reservation;
            PaiementEffectue = false;
            MessagePaiement = string.Empty;

            MettreAJourCompteARebours();
            _compteARebours.Start();
        }
        catch (Exception ex)
        {
            ErreursReservation = MessageServeur(ex);
        }
    }

    /// <summary>
    /// Simule la réussite du paiement. En production, c'est le module D (Paiements) qui prévient le serveur.
    /// </summary>
    private async Task SimulerPaiementAsync()
    {
        if (ReservationCreee is null)
            return;

        try
        {
            var resultat = await _api.SimulerPaiementAsync(ReservationCreee.Id);

            MessagePaiement = resultat.Message;

            if (resultat.Succes)
            {
                PaiementEffectue = true;
                _compteARebours.Stop();
                TempsRestantTexte = "Paiement reçu : votre réservation est confirmée.";
            }
        }
        catch (Exception ex)
        {
            MessagePaiement = MessageServeur(ex);
        }
    }

    private void MettreAJourCompteARebours()
    {
        if (ReservationCreee is null || PaiementEffectue)
            return;

        var reste = ReservationCreee.ExpireLe - DateTime.Now;

        if (reste <= TimeSpan.Zero)
        {
            _compteARebours.Stop();
            TempsRestantTexte = "Le délai de 30 minutes est dépassé : la réservation a expiré.";
            return;
        }

        TempsRestantTexte = $"Temps restant pour payer : {(int)reste.TotalMinutes:00}:{reste.Seconds:00}";
    }

    private void NouvelleReservation()
    {
        ReinitialiserReservation();
        DepartChoisi = null;
        Departs.Clear();
    }

    private void ReinitialiserReservation()
    {
        _compteARebours.Stop();
        _delaiRecalcul.Stop();
        ReservationCreee = null;
        PaiementEffectue = false;
        MessagePaiement = string.Empty;
        TempsRestantTexte = string.Empty;
        ErreursReservation = string.Empty;
        MessageSieges = string.Empty;
        CodePromo = string.Empty;
        EffacerRecap("Renseignez les passagers pour voir le prix.");
    }

    private static string MessageServeur(Exception ex) =>
        "Impossible de joindre le serveur. Vérifiez qu'AgenceVoyage.Server est bien démarré. (" + ex.Message + ")";
}
