using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Shared.Reservations.Dtos;

/// <summary>Un siège avec son état, pour l'affichage du plan.</summary>
public class SiegeEtatDto
{
    public int SiegeId { get; set; }
    public int Numero { get; set; }
    public int Rangee { get; set; }
    public int Colonne { get; set; }
    public EtatSiege Etat { get; set; }

    /// <summary>Vrai si le siège est bloqué par le client qui regarde le plan (il pourra l'afficher en bleu).</summary>
    public bool BloqueParLeClient { get; set; }
}

/// <summary>Résultat d'une demande de blocage de sièges.</summary>
public class ResultatBlocageDto
{
    public List<string> Erreurs { get; set; } = new();
    public List<int> SiegesBloques { get; set; } = new();
    public List<int> SiegesRefuses { get; set; } = new();

    /// <summary>Moment où le blocage prend fin si le paiement n'est pas confirmé.</summary>
    public DateTime? ExpireLe { get; set; }

    public bool Succes => Erreurs.Count == 0;
}