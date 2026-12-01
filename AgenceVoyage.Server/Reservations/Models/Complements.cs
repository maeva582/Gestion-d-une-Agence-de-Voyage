using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Server.Reservations.Models;

/// <summary>Un client qui attend qu'une place se libère sur un départ complet.</summary>
public class InscriptionListeAttente
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int DepartId { get; set; }
    public int NombrePlaces { get; set; }
    public DateTime DateInscription { get; set; }
    public StatutListeAttente Statut { get; set; }

    // Copie des informations du départ, pour l'affichage
    public string VilleDepart { get; set; } = string.Empty;
    public string VilleArrivee { get; set; } = string.Empty;
    public DateTime DateHeureDepart { get; set; }
}

/// <summary>Avis et note (de 1 à 5) laissés après un voyage.</summary>
public class Avis
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public int ClientId { get; set; }
    public int DepartId { get; set; }
    public int Note { get; set; }
    public string Commentaire { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Trajet { get; set; } = string.Empty;
}

/// <summary>Un passager enregistré par le client pour ne plus avoir à le ressaisir.</summary>
public class PassagerFrequent
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;

    /// <summary>On garde l'année de naissance (et non l'âge) pour que l'âge reste exact avec le temps.</summary>
    public int AnneeNaissance { get; set; }
}
