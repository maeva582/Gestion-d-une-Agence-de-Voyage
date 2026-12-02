namespace AgenceVoyage.Shared.Reservations.Contrats;

/// <summary>Demande de paiement envoyée au module D.</summary>
public class DemandePaiementDto
{
    public int ReservationId { get; set; }
    public string Reference { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int MontantFcfa { get; set; }

    /// <summary>Après cette date, la réservation expire et le paiement ne doit plus être accepté.</summary>
    public DateTime ExpireLe { get; set; }
}

public class ResultatDemandePaiementDto
{
    /// <summary>True si la demande a bien été prise en compte (pas encore payée).</summary>
    public bool Acceptee { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>Demande de remboursement envoyée au module D, qui fait le traitement financier.</summary>
public class DemandeRemboursementDto
{
    public int ReservationId { get; set; }
    public int MontantRemboursableFcfa { get; set; }
    public string Motif { get; set; } = string.Empty;
}

public interface IPaiementService
{
    Task<ResultatDemandePaiementDto> DemanderPaiementAsync(DemandePaiementDto demande);
}

public interface IRemboursementService
{
    Task DemanderRemboursementAsync(DemandeRemboursementDto demande);
}

public interface INotificationService
{
    Task NotifierAsync(int clientId, string type, string message);
}