namespace AgenceVoyage.Shared.Reservations.Enums;

/// <summary>
/// État d'un siège pour un départ donné, tel que le serveur le connaît.
/// Le bleu « sélectionné » n'existe pas ici : il n'est connu que de
/// l'écran du client, car c'est un choix local qui n'est pas encore bloqué.
/// </summary>
public enum EtatSiege
{
    Libre = 0,    // vert
    Occupe = 1,   // rouge : réservé et payé (ou en cours de confirmation)
    Bloque = 2    // orange : bloqué 30 minutes par un autre client
}