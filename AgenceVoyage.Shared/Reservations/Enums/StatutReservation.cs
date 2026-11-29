namespace AgenceVoyage.Shared.Reservations.Enums;

/// <summary>
/// Cycle de vie d'une réservation.
/// Elle n'est confirmée qu'après confirmation du paiement (module D).
/// </summary>
public enum StatutReservation
{
    EnAttentePaiement = 0,
    Confirmee = 1,
    Annulee = 2,
    Expiree = 3
}