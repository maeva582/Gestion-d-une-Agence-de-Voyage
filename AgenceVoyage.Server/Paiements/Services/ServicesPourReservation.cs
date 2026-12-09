using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Reservations.Contrats;
// Le module C a des classes qui portent le même nom que celles du module D :
// on nomme ici explicitement les deux classes du module D dont on a besoin.
using LignePaiementDto = AgenceVoyage.Shared.Paiements.Dtos.LignePaiementDto;
using LigneRemboursementDto = AgenceVoyage.Shared.Paiements.Dtos.LigneRemboursementDto;

namespace AgenceVoyage.Server.Paiements.Services;

/// <summary>
/// Vraie version (module D) du contrat IPaiementService défini par le module C.
/// Remplace la simulation de C : chaque réservation créée devient un paiement « En attente »
/// visible par le comptable.
/// </summary>
public class PaiementServiceModuleD : IPaiementService
{
    private readonly RegistreFinances _registre;
    private readonly TimeProvider _horloge;

    public PaiementServiceModuleD(RegistreFinances registre, TimeProvider horloge)
    {
        _registre = registre;
        _horloge = horloge;
    }

    public Task<ResultatDemandePaiementDto> DemanderPaiementAsync(DemandePaiementDto demande)
    {
        if (demande.MontantFcfa <= 0)
            return Task.FromResult(new ResultatDemandePaiementDto
            {
                Acceptee = false,
                Message = "Le montant à payer doit être supérieur à 0."
            });

        _registre.AjouterPaiement(new LignePaiementDto
        {
            Id = Guid.NewGuid(),
            ReservationId = demande.ReservationId,
            ReferenceReservation = demande.Reference,
            MontantFcfa = demande.MontantFcfa,
            Mode = null, // choisi par le guichetier au moment de l'encaissement
            Statut = StatutPaiement.EnAttente,
            Date = _horloge.GetLocalNow().DateTime,
            Message = $"À payer avant {demande.ExpireLe:HH:mm}."
        });

        return Task.FromResult(new ResultatDemandePaiementDto
        {
            Acceptee = true,
            Message = $"Paiement de {demande.MontantFcfa} FCFA en attente : à régler avant {demande.ExpireLe:HH:mm}."
        });
    }
}

/// <summary>
/// Vraie version (module D) du contrat IRemboursementService défini par le module C.
/// Le module C calcule le montant (80 / 50 / 0 %) ; le module D enregistre le remboursement
/// et applique la règle des 50 000 FCFA (validation de l'administrateur).
/// </summary>
public class RemboursementServiceModuleD : IRemboursementService
{
    private readonly RegistreFinances _registre;
    private readonly TimeProvider _horloge;

    public RemboursementServiceModuleD(RegistreFinances registre, TimeProvider horloge)
    {
        _registre = registre;
        _horloge = horloge;
    }

    public Task DemanderRemboursementAsync(DemandeRemboursementDto demande)
    {
        if (demande.MontantRemboursableFcfa <= 0)
            return Task.CompletedTask;

        bool validationAdmin = demande.MontantRemboursableFcfa > CalculateurRemboursement.SeuilValidationAdminFcfa;
        var paiement = _registre.DernierPaiement(demande.ReservationId);

        _registre.AjouterRemboursement(new LigneRemboursementDto
        {
            Id = Guid.NewGuid(),
            ReservationId = demande.ReservationId,
            ReferenceReservation = paiement?.ReferenceReservation ?? $"Réservation {demande.ReservationId}",
            MontantFcfa = demande.MontantRemboursableFcfa,
            Motif = demande.Motif,
            // Au-delà de 50 000 FCFA : en attente de l'administrateur. Sinon : prêt à être versé.
            Statut = validationAdmin ? StatutRemboursement.EnAttente : StatutRemboursement.Valide,
            NecessiteValidationAdmin = validationAdmin,
            Date = _horloge.GetLocalNow().DateTime
        });

        return Task.CompletedTask;
    }
}
