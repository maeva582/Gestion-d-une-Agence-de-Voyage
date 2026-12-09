using AgenceVoyage.Shared.Paiements.Enums;

namespace AgenceVoyage.Shared.Paiements.Dtos;

/// <summary>Une ligne de la liste des paiements (écran du comptable).</summary>
public class LignePaiementDto
{
    public Guid Id { get; set; }

    /// <summary>Identifiant de la réservation dans le module C.</summary>
    public int ReservationId { get; set; }

    public string ReferenceReservation { get; set; } = string.Empty;
    public int MontantFcfa { get; set; }
    /// <summary>Vide tant que le paiement n'est pas encaissé.</summary>
    public ModeEncaissement? Mode { get; set; }
    public StatutPaiement Statut { get; set; }
    public string? RefOperateur { get; set; }
    public DateTime Date { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>Une ligne de la liste des remboursements (écran du comptable).</summary>
public class LigneRemboursementDto
{
    public Guid Id { get; set; }
    public int ReservationId { get; set; }
    public string ReferenceReservation { get; set; } = string.Empty;
    public int MontantFcfa { get; set; }
    public string Motif { get; set; } = string.Empty;
    public StatutRemboursement Statut { get; set; }
    public DateTime Date { get; set; }

    /// <summary>Vrai au-delà de 50 000 FCFA : l'administrateur doit valider.</summary>
    public bool NecessiteValidationAdmin { get; set; }
}

/// <summary>Totaux affichés en haut de l'écran du comptable.</summary>
public class ResumeFinancesDto
{
    public int TotalEncaisseFcfa { get; set; }
    public int TotalRembourseFcfa { get; set; }
    public int PaiementsEnAttente { get; set; }
    public int RemboursementsAValider { get; set; }
}

/// <summary>Ce que le contrôleur envoie : le texte du QR code ou le numéro du billet.</summary>
public class ValiderBilletRequeteDto
{
    public string CodeOuNumero { get; set; } = string.Empty;

    /// <summary>Départ contrôlé. Vide = pas de vérification du départ.</summary>
    public Guid? DepartId { get; set; }
}

/// <summary>Réponse simple à une action (valider, refuser, verser…).</summary>
public class ResultatActionDto
{
    public bool Succes { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>Ce que le guichetier envoie pour encaisser une réservation.</summary>
public class EncaisserRequeteDto
{
    public ModeEncaissement Mode { get; set; }

    /// <summary>Mobile Money : numéro du client (9 chiffres).</summary>
    public string? Telephone { get; set; }

    /// <summary>Carte : numéro de la carte (16 chiffres).</summary>
    public string? NumeroCarte { get; set; }

    /// <summary>Espèces : somme donnée par le client, pour calculer la monnaie à rendre.</summary>
    public int? MontantRecuFcfa { get; set; }
}
