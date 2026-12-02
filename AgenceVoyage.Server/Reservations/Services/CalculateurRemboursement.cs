using AgenceVoyage.Shared.Reservations.Dtos;

namespace AgenceVoyage.Server.Reservations.Services;

/// <summary>
/// Calcule le montant remboursable d'une annulation :
/// plus de 48 h avant le départ : 80 % ; de 48 h à 12 h : 50 % ; moins de 12 h : 0 %.
/// Le module Réservation calcule le montant, le module D fait le remboursement effectif.
/// </summary>
public class CalculateurRemboursement
{
    public const int SeuilHeuresPlein = 48;
    public const int SeuilHeuresMinimum = 12;
    public const int PourcentagePlein = 80;
    public const int PourcentageMoyen = 50;
    public const int PourcentageNul = 0;

    public ApercuAnnulationDto Calculer(DateTime dateHeureDepart, DateTime maintenant, int montantPayeFcfa)
    {
        var apercu = new ApercuAnnulationDto { MontantPayeFcfa = montantPayeFcfa };
        var delai = dateHeureDepart - maintenant;

        if (delai <= TimeSpan.Zero)
        {
            apercu.AnnulationPossible = false;
            apercu.Message = "Le départ est déjà passé : l'annulation n'est plus possible.";
            return apercu;
        }

        apercu.AnnulationPossible = true;
        apercu.HeuresAvantDepart = (int)Math.Floor(delai.TotalHours);

        if (delai.TotalHours > SeuilHeuresPlein)
            apercu.PourcentageRemboursement = PourcentagePlein;
        else if (delai.TotalHours >= SeuilHeuresMinimum)
            apercu.PourcentageRemboursement = PourcentageMoyen;
        else
            apercu.PourcentageRemboursement = PourcentageNul;

        apercu.MontantRemboursableFcfa = (int)Math.Round(
            montantPayeFcfa * apercu.PourcentageRemboursement / 100m, MidpointRounding.AwayFromZero);

        apercu.Message = apercu.PourcentageRemboursement == 0
            ? $"Annulation à {apercu.HeuresAvantDepart} h du départ : aucun remboursement."
            : $"Annulation à {apercu.HeuresAvantDepart} h du départ : remboursement de {apercu.PourcentageRemboursement} % ({apercu.MontantRemboursableFcfa} FCFA).";

        return apercu;
    }
}
