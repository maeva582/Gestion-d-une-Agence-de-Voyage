namespace AgenceVoyage.Shared.Reservations.Dtos;

/// <summary>Résultat d'une validation : la liste des erreurs à afficher au client.</summary>
public class ResultatValidationDto
{
    public List<string> Erreurs { get; set; } = new();

    public bool EstValide => Erreurs.Count == 0;
}