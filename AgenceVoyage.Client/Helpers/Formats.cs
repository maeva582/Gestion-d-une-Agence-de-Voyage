using AgenceVoyage.Shared;
using System.Globalization;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Client.Helpers;

/// <summary>Mise en forme des montants, dates et libellés affichés à l'écran.</summary>
public static class Formats
{
    private static readonly CultureInfo Francais = new("fr-FR");

    public static string Fcfa(int montant) => montant.ToString("N0", Francais) + " FCFA";

    public static string Date(DateTime date) => date.ToString("dd/MM/yyyy", Francais);

    public static string DateHeure(DateTime date) => date.ToString("dd/MM/yyyy HH:mm", Francais);

    public static string Heure(DateTime date) => date.ToString("HH:mm", Francais);

    public static string LibelleStatut(StatutReservation statut) => statut switch
    {
        StatutReservation.EnAttente => "En attente de paiement",
        StatutReservation.Confirmee => "Confirmée",
        StatutReservation.Annulee => "Annulée",
        StatutReservation.Expiree => "Expirée",
        _ => statut.ToString()
    };

    public static string LibelleTypeBus(TypeBus type) => type switch
    {
        TypeBus.Vip => "VIP",
        TypeBus.Classique => "Classique",
        _ => type.ToString()
    };

    public static string LibelleCategorie(CategoriePassager categorie) => categorie switch
    {
        CategoriePassager.Adulte => "Adulte",
        CategoriePassager.Enfant => "Enfant",
        CategoriePassager.Bebe => "Bébé",
        _ => categorie.ToString()
    };

    public static string LibelleStatutListeAttente(StatutListeAttente statut) => statut switch
    {
        StatutListeAttente.EnAttente => "En attente d'une place",
        StatutListeAttente.Notifie => "Une place s'est libérée : réservez vite !",
        StatutListeAttente.Annulee => "Annulée",
        _ => statut.ToString()
    };

    /// <summary>Lit un nombre saisi par le client, avec une virgule ou un point.</summary>
    public static bool TryLireDecimal(string? texte, out decimal valeur)
    {
        valeur = 0;

        if (string.IsNullOrWhiteSpace(texte))
            return false;

        return decimal.TryParse(texte.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out valeur);
    }
}
