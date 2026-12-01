using AgenceVoyage.Shared;
using System.Windows;
using System.Windows.Media;
using AgenceVoyage.Client.Helpers;
using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Enums;
using AgenceVoyage.Shared.Reservations.Regles;

namespace AgenceVoyage.Client.ViewModels;

// Ces classes « habillent » les données du serveur (DTOs) avec les textes affichés à l'écran.

/// <summary>Une carte de départ dans les résultats de recherche.</summary>
public class DepartCardItem
{
    public DepartCardItem(DepartResultatDto resultat)
    {
        Resultat = resultat;
    }

    public DepartResultatDto Resultat { get; }
    public DepartDto Depart => Resultat.Depart;

    public string Titre => $"{Depart.VilleDepart} → {Depart.VilleArrivee}";
    public string Horaire => $"Départ le {Formats.Date(Depart.DateHeureDepart)} à {Formats.Heure(Depart.DateHeureDepart)}";
    public string TypeBusTexte => "Bus " + Formats.LibelleTypeBus(Depart.TypeDeBus);
    public string TarifTexte => "Tarif adulte : " + Formats.Fcfa(Depart.TarifAdulteFcfa);

    public string PlacesTexte =>
        Resultat.EstComplet ? "Complet"
        : Resultat.PlacesSuffisantes ? $"{Depart.PlacesRestantes} place(s) disponible(s)"
        : $"Seulement {Depart.PlacesRestantes} place(s) disponible(s)";

    public bool PeutReserver => !Resultat.EstComplet && Resultat.PlacesSuffisantes;
    public bool PeutListeAttente => !PeutReserver;
}

/// <summary>Un siège du plan : sa couleur dépend de son état (vert, rouge, orange) ou de la sélection (bleu).</summary>
public class SeatItem : ViewModelBase
{
    private static readonly Brush Vert = Creer("#2E9E4F");
    private static readonly Brush Rouge = Creer("#D32F2F");
    private static readonly Brush Orange = Creer("#F59A23");
    private static readonly Brush Bleu = Creer("#1E88E5");

    private bool _estSelectionne;

    public SeatItem(SiegeEtatDto siege)
    {
        SiegeId = siege.SiegeId;
        Numero = siege.Numero;
        Colonne = siege.Colonne;
        Etat = siege.Etat;
    }

    public int SiegeId { get; }
    public int Numero { get; }
    public int Colonne { get; }
    public EtatSiege Etat { get; }

    public bool IsSelected
    {
        get => _estSelectionne;
        set
        {
            if (SetProperty(ref _estSelectionne, value))
            {
                OnPropertyChanged(nameof(Couleur));
                OnPropertyChanged(nameof(Info));
            }
        }
    }

    public Brush Couleur =>
        IsSelected ? Bleu
        : Etat switch
        {
            EtatSiege.Libre => Vert,
            EtatSiege.Occupe => Rouge,
            _ => Orange
        };

    /// <summary>Un espace plus large après la 2e colonne représente l'allée du bus.</summary>
    public Thickness Marge => new(0, 0, Colonne == 2 ? 28 : 4, 4);

    public string Info =>
        IsSelected ? $"Siège {Numero} : sélectionné"
        : Etat switch
        {
            EtatSiege.Libre => $"Siège {Numero} : libre",
            EtatSiege.Occupe => $"Siège {Numero} : occupé",
            _ => $"Siège {Numero} : bloqué temporairement"
        };

    private static Brush Creer(string couleur)
    {
        var pinceau = (SolidColorBrush)new BrushConverter().ConvertFromString(couleur)!;
        pinceau.Freeze();
        return pinceau;
    }
}

/// <summary>Un passager en cours de saisie, avec ses bagages.</summary>
public class PassagerItem : ViewModelBase
{
    private string _nom = string.Empty;
    private string _prenom = string.Empty;
    private string _ageTexte = string.Empty;
    private bool _bagageCabine;
    private bool _bagageSoute;
    private string _poidsTexte = string.Empty;
    private int? _siegeId;
    private string _siegeTexte = string.Empty;

    public PassagerItem()
    {
        AttribuerSiege(null);
    }

    /// <summary>Prévient la page qu'une information a changé (pour recalculer le prix).</summary>
    public event EventHandler? Modifie;

    private void Prevenir() => Modifie?.Invoke(this, EventArgs.Empty);

    public string Nom
    {
        get => _nom;
        set { if (SetProperty(ref _nom, value)) Prevenir(); }
    }

    public string Prenom
    {
        get => _prenom;
        set { if (SetProperty(ref _prenom, value)) Prevenir(); }
    }

    public string AgeTexte
    {
        get => _ageTexte;
        set
        {
            if (SetProperty(ref _ageTexte, value))
            {
                OnPropertyChanged(nameof(Age));
                OnPropertyChanged(nameof(CategorieTexte));
                OnPropertyChanged(nameof(NecessiteSiege));
                Prevenir();
            }
        }
    }

    public bool BagageCabine
    {
        get => _bagageCabine;
        set { if (SetProperty(ref _bagageCabine, value)) Prevenir(); }
    }

    public bool BagageSoute
    {
        get => _bagageSoute;
        set
        {
            if (SetProperty(ref _bagageSoute, value))
            {
                OnPropertyChanged(nameof(PoidsVisible));
                Prevenir();
            }
        }
    }

    public string PoidsTexte
    {
        get => _poidsTexte;
        set { if (SetProperty(ref _poidsTexte, value)) Prevenir(); }
    }

    public bool PoidsVisible => BagageSoute;

    /// <summary>L'âge, ou null s'il est vide ou invalide.</summary>
    public int? Age => int.TryParse(AgeTexte, out int age) && RegleCategorie.EstAgeValide(age) ? age : null;

    public string CategorieTexte =>
        Age is int age ? Formats.LibelleCategorie(RegleCategorie.DeterminerCategorie(age)) : "Catégorie : à venir";

    /// <summary>Tant que l'âge est inconnu, on suppose que le passager a besoin d'un siège.</summary>
    public bool NecessiteSiege =>
        Age is not int age || RegleCategorie.NecessiteSiege(RegleCategorie.DeterminerCategorie(age));

    public decimal PoidsSouteKg =>
        BagageSoute && Formats.TryLireDecimal(PoidsTexte, out decimal poids) ? poids : 0;

    public int? SiegeId => _siegeId;

    public string SiegeTexte
    {
        get => _siegeTexte;
        private set => SetProperty(ref _siegeTexte, value);
    }

    public void AttribuerSiege(SeatItem? siege)
    {
        _siegeId = siege?.SiegeId;
        OnPropertyChanged(nameof(SiegeId));

        SiegeTexte = siege is not null ? $"Siège {siege.Numero}"
            : NecessiteSiege ? "Siège : à choisir"
            : "Sur les genoux d'un adulte";
    }
}

/// <summary>Une réservation dans la liste « Mes réservations ».</summary>
public class ReservationItem
{
    public ReservationItem(ReservationDto reservation)
    {
        Reservation = reservation;
    }

    public ReservationDto Reservation { get; }

    public int Id => Reservation.Id;
    public string Reference => Reservation.Reference;
    public string Titre => $"{Reservation.VilleDepart} → {Reservation.VilleArrivee}";
    public string DepartTexte => $"Départ le {Formats.Date(Reservation.DateHeureDepart)} à {Formats.Heure(Reservation.DateHeureDepart)} · Bus {Formats.LibelleTypeBus(Reservation.TypeDeBus)}";
    public string StatutTexte => Formats.LibelleStatut(Reservation.Statut);
    public string TotalTexte => Formats.Fcfa(Reservation.MontantTotalFcfa);

    public bool PeutAnnuler => Reservation.Statut is StatutReservation.EnAttente or StatutReservation.Confirmee;
    public bool PeutModifier => Reservation.Statut == StatutReservation.Confirmee;
    public bool PeutPayer => Reservation.Statut == StatutReservation.EnAttente;

    public string DelaiPaiementTexte =>
        PeutPayer ? $"À payer avant {Formats.DateHeure(Reservation.ExpireLe)}" : string.Empty;

    public string RemboursementTexte =>
        Reservation.Statut == StatutReservation.Annulee && Reservation.MontantRemboursableFcfa > 0
            ? $"Remboursement : {Reservation.PourcentageRemboursement} % soit {Formats.Fcfa(Reservation.MontantRemboursableFcfa)} (traité par le module de paiement)"
            : string.Empty;

    public IReadOnlyList<string> LignesPassagers => Reservation.Passagers.Select(p =>
    {
        string siege = p.SiegeId.HasValue ? $"siège {p.SiegeId}" : "sur les genoux d'un adulte";
        string bagage = p.BagageSoute ? $"soute {p.PoidsSouteKg:0.#} kg" : "pas de bagage en soute";
        return $"{p.Nom} {p.Prenom} · {Formats.LibelleCategorie(p.Categorie)} · {siege} · {bagage}";
    }).ToList();

    public IReadOnlyList<string> LignesPrix
    {
        get
        {
            var lignes = new List<string> { $"Billets : {Formats.Fcfa(Reservation.MontantBilletsFcfa)}" };

            if (Reservation.MontantRemiseFcfa > 0)
                lignes.Add($"Remise ({Reservation.PourcentageRemise} %) : -{Formats.Fcfa(Reservation.MontantRemiseFcfa)}");

            if (Reservation.MontantSupplementsFcfa > 0)
                lignes.Add($"Supplément bagages : {Formats.Fcfa(Reservation.MontantSupplementsFcfa)}");

            lignes.Add($"Total : {Formats.Fcfa(Reservation.MontantTotalFcfa)}");
            return lignes;
        }
    }
}

/// <summary>Un voyage effectué, dans l'historique et dans la page des avis.</summary>
public class HistoriqueItem
{
    public HistoriqueItem(HistoriqueVoyageDto voyage)
    {
        Voyage = voyage;
    }

    public HistoriqueVoyageDto Voyage { get; }

    public int ReservationId => Voyage.Reservation.Id;
    public bool AvisDepose => Voyage.AvisDepose;
    public string Reference => Voyage.Reservation.Reference;
    public string Titre => $"{Voyage.Reservation.VilleDepart} → {Voyage.Reservation.VilleArrivee}";
    public string DateTexte => $"Voyage du {Formats.Date(Voyage.Reservation.DateHeureDepart)} à {Formats.Heure(Voyage.Reservation.DateHeureDepart)}";
    public string TotalTexte => Formats.Fcfa(Voyage.Reservation.MontantTotalFcfa);
    public string NoteTexte => Voyage.Note is int note ? $"Votre note : {note}/5" : "Pas encore noté";
}

/// <summary>Une inscription sur la liste d'attente.</summary>
public class ListeAttenteItem
{
    public ListeAttenteItem(ListeAttenteDto inscription)
    {
        Inscription = inscription;
    }

    public ListeAttenteDto Inscription { get; }

    public int Id => Inscription.Id;
    public string Titre => $"{Inscription.VilleDepart} → {Inscription.VilleArrivee}";
    public string DepartTexte => $"Départ le {Formats.Date(Inscription.DateHeureDepart)} à {Formats.Heure(Inscription.DateHeureDepart)}";
    public string PlacesTexte => $"{Inscription.NombrePlaces} place(s) demandée(s) · inscrit le {Formats.Date(Inscription.DateInscription)}";
    public string StatutTexte => Formats.LibelleStatutListeAttente(Inscription.Statut);
    public bool PlaceDisponible => Inscription.Statut == StatutListeAttente.Notifie;
}
