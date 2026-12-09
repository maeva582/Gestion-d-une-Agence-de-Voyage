using AgenceVoyage.Shared.Reservations.Contrats;

namespace AgenceVoyage.Server.Reservations.Simulations;

/// <summary>Faux service de paiement du module D : accepte toutes les demandes.</summary>
public class PaiementServiceSimule : IPaiementService
{
    public Task<ResultatDemandePaiementDto> DemanderPaiementAsync(DemandePaiementDto demande)
    {
        return Task.FromResult(new ResultatDemandePaiementDto
        {
            Acceptee = true,
            Message = $"Demande de paiement de {demande.MontantFcfa} FCFA enregistrée (simulation)."
        });
    }
}

/// <summary>Faux service de remboursement : garde les demandes en mémoire pour les tests.</summary>
public class RemboursementServiceSimule : IRemboursementService
{
    public List<DemandeRemboursementDto> DemandesRecues { get; } = new();

    public Task DemanderRemboursementAsync(DemandeRemboursementDto demande)
    {
        DemandesRecues.Add(demande);
        return Task.CompletedTask;
    }
}

/// <summary>Faux service de notification : garde les messages en mémoire au lieu de les envoyer.</summary>
public class NotificationServiceSimule : INotificationService
{
    public List<(int ClientId, string Type, string Message)> Envoyees { get; } = new();

    public Task NotifierAsync(int clientId, string type, string message)
    {
        Envoyees.Add((clientId, type, message));
        return Task.CompletedTask;
    }
}