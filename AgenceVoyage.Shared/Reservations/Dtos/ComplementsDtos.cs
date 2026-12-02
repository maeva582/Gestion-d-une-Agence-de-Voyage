using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Shared.Reservations.Dtos;

/// <summary>Résultat de l'aperçu du prix (écran récapitulatif), avant la création de la réservation.</summary>
public class ResultatApercuPrixDto
{
    public List<string> Erreurs { get; set; } = new();
    public ResultatPrixDto? Prix { get; set; }

    public bool Succes => Erreurs.Count == 0 && Prix is not null;
}

// ---------------- Liste d'attente ----------------

public class InscriptionListeAttenteDto
{
    public int DepartId { get; set; }
    public int NombrePlaces { get; set; } = 1;
}

public class ListeAttenteDto
{
    public int Id { get; set; }
    public int DepartId { get; set; }
    public int NombrePlaces { get; set; }
    public DateTime DateInscription { get; set; }
    public StatutListeAttente Statut { get; set; }
    public string VilleDepart { get; set; } = string.Empty;
    public string VilleArrivee { get; set; } = string.Empty;
    public DateTime DateHeureDepart { get; set; }
}

// ---------------- Avis et historique ----------------

public class DeposerAvisDto
{
    public int ReservationId { get; set; }
    public int Note { get; set; }
    public string? Commentaire { get; set; }
}

public class AvisDto
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public int Note { get; set; }
    public string Commentaire { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Trajet { get; set; } = string.Empty;
}

/// <summary>Un voyage déjà effectué, avec l'avis éventuel du client.</summary>
public class HistoriqueVoyageDto
{
    public ReservationDto Reservation { get; set; } = new();
    public bool AvisDepose { get; set; }
    public int? Note { get; set; }
}

// ---------------- Passagers fréquents ----------------

public class PassagerFrequentDto
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;

    /// <summary>Âge actuel, recalculé à partir de l'année de naissance enregistrée.</summary>
    public int Age { get; set; }
}

public class AjouterPassagerFrequentDto
{
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public int Age { get; set; }
}
