namespace AgenceVoyage.Shared.Paiements.Enums;

/// <summary>
/// Comment le guichetier encaisse une réservation.
/// (L'énumération commune ModePaiement du module A n'a pas les espèces.)
/// </summary>
public enum ModeEncaissement
{
    Especes = 0,
    MobileMoney = 1,
    Carte = 2
}
