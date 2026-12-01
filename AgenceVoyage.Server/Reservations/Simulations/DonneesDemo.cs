using AgenceVoyage.Shared;
using AgenceVoyage.Server.Reservations.Models;
using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Server.Reservations.Simulations;

/// <summary>
/// Données d'exemple pour la démonstration : un voyage déjà effectué (il y a 3 jours),
/// pour pouvoir tester l'historique et les avis sans attendre un vrai départ.
/// À retirer quand la vraie base de données sera branchée.
/// </summary>
public static class DonneesDemo
{
    public static async Task InitialiserAsync(IStockageReservations stockage, IHorloge horloge)
    {
        var maintenant = horloge.Maintenant;
        var depart = maintenant.Date.AddDays(-3).AddHours(8);

        await stockage.AjouterAsync(new Reservation
        {
            ClientId = 1,
            DepartId = 0,
            Statut = StatutReservation.Confirmee,
            DateCreation = depart.AddDays(-5),
            ExpireLe = depart.AddDays(-5).AddMinutes(30),
            DateConfirmation = depart.AddDays(-5).AddMinutes(5),
            NomLigne = "Yaoundé–Douala",
            VilleDepart = "Yaoundé",
            VilleArrivee = "Douala",
            DateHeureDepart = depart,
            TypeDeBus = TypeBus.Classique,
            TarifAdulteFcfa = 5000,
            TypeRemise = TypeRemise.Aucune,
            MontantBilletsFcfa = 5000,
            MontantTotalFcfa = 5000,
            Passagers = new List<PassagerReservation>
            {
                new()
                {
                    Nom = "MENDENG",
                    Prenom = "Jean",
                    Age = 30,
                    Categorie = CategoriePassager.Adulte,
                    SiegeId = 12,
                    TarifFcfa = 5000
                }
            }
        });
    }
}
