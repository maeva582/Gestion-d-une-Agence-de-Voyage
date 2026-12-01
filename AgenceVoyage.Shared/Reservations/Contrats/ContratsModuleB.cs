using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Shared.Reservations.Contrats;

/// <summary>Critères de la recherche de voyage saisis par le client.</summary>
public class CritereRechercheDto
{
    public string VilleDepart { get; set; } = string.Empty;
    public string VilleArrivee { get; set; } = string.Empty;
    public DateOnly Date { get; set; }

    /// <summary>Nombre de places à réserver (les bébés n'occupent pas de siège).</summary>
    public int NombrePlaces { get; set; } = 1;

    /// <summary>Null = tous les types de bus.</summary>
    public TypeBus? TypeDeBus { get; set; }
}

/// <summary>Un départ programmé, fourni par le module B.</summary>
public class DepartDto
{
    public int Id { get; set; }
    public string NomLigne { get; set; } = string.Empty;
    public string VilleDepart { get; set; } = string.Empty;
    public string VilleArrivee { get; set; } = string.Empty;
    public DateTime DateHeureDepart { get; set; }
    public TypeBus TypeDeBus { get; set; }

    /// <summary>Tarif adulte du trajet pour ce type de bus, en FCFA.</summary>
    public int TarifAdulteFcfa { get; set; }

    public int NombrePlacesTotal { get; set; }
    public int PlacesRestantes { get; set; }
}

/// <summary>Un siège du bus d'un départ (son emplacement dans le plan).</summary>
public class SiegeDto
{
    public int Id { get; set; }
    public int Numero { get; set; }
    public int Rangee { get; set; }
    public int Colonne { get; set; }
}

/// <summary>Ce que le module Réservation attend du module B.</summary>
public interface IDepartService
{
    Task<IReadOnlyList<DepartDto>> RechercherAsync(CritereRechercheDto critere);

    /// <summary>Retourne le départ, ou null s'il n'existe pas.</summary>
    Task<DepartDto?> ObtenirAsync(int departId);

    /// <summary>Liste des sièges du bus du départ. L'état de chaque siège (libre, occupé, bloqué) est calculé par le module Réservation.</summary>
    Task<IReadOnlyList<SiegeDto>> ObtenirSiegesAsync(int departId);
}