namespace AgenceVoyage.Shared.Reservations.Dtos;

/// <summary>Ce que le client obtiendrait s'il annulait maintenant (affiché avant de confirmer).</summary>
public class ApercuAnnulationDto
{
    public int ReservationId { get; set; }
    public bool AnnulationPossible { get; set; }
    public string Message { get; set; } = string.Empty;
    public int HeuresAvantDepart { get; set; }
    public int PourcentageRemboursement { get; set; }
    public int MontantPayeFcfa { get; set; }
    public int MontantRemboursableFcfa { get; set; }
}

public class ResultatAnnulationDto
{
    public bool Succes { get; set; }
    public string Message { get; set; } = string.Empty;
    public int PourcentageRemboursement { get; set; }
    public int MontantRemboursableFcfa { get; set; }
}

/// <summary>Nouveaux sièges d'une réservation confirmée, dans l'ordre des passagers qui ont un siège.</summary>
public class ModifierSiegesDto
{
    public List<int> SiegeIds { get; set; } = new();
}
