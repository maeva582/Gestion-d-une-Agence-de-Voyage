using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Shared.Reservations.Contrats;

namespace AgenceVoyage.Tests.Reservations;

// Petites classes partagées par les tests de l'annulation, de la liste d'attente, des avis
// et des passagers fréquents.

/// <summary>Horloge dont on choisit l'heure : permet de « voyager dans le temps » dans les tests.</summary>
internal class HorlogeFixe : IHorloge
{
    public DateTime Maintenant { get; set; }
}

/// <summary>Client connecté choisi par le test (null = personne n'est connecté).</summary>
internal class ContexteFactice : IContexteUtilisateur
{
    public int? ClientId { get; set; } = 1;
}

/// <summary>Faux module de paiement : accepte ou refuse les demandes, et les retient.</summary>
internal class PaiementFactice : IPaiementService
{
    public bool Accepter { get; set; } = true;
    public List<DemandePaiementDto> Demandes { get; } = new();

    public Task<ResultatDemandePaiementDto> DemanderPaiementAsync(DemandePaiementDto demande)
    {
        Demandes.Add(demande);
        return Task.FromResult(new ResultatDemandePaiementDto
        {
            Acceptee = Accepter,
            Message = Accepter ? "OK" : "Service indisponible"
        });
    }
}
