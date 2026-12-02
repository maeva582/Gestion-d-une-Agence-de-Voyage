using AgenceVoyage.Shared.Reservations.Contrats;

namespace AgenceVoyage.Shared.Reservations.Dtos;

/// <summary>Un départ trouvé, avec ce qu'il faut pour l'afficher sur une carte.</summary>
public class DepartResultatDto
{
    public DepartDto Depart { get; set; } = new();

    /// <summary>Plus aucune place : on propose la liste d'attente.</summary>
    public bool EstComplet { get; set; }

    /// <summary>Assez de places pour le nombre de passagers demandé.</summary>
    public bool PlacesSuffisantes { get; set; }
}

/// <summary>Résultat d'une recherche : soit des erreurs de saisie, soit des départs.</summary>
public class ResultatRechercheDto
{
    public List<string> Erreurs { get; set; } = new();
    public List<DepartResultatDto> Departs { get; set; } = new();

    public bool EstValide => Erreurs.Count == 0;
}