using AgenceVoyage.Client.Navigation;
using AgenceVoyage.Client.Views;
using AgenceVoyage.Shared;

namespace AgenceVoyage.Client.Modules.Reservation;

// Module C (réservation) : remplacer chaque PlaceholderView par le vrai écran.
public sealed class ReservationScreens : IScreenProvider
{
    public IEnumerable<NavItem> GetScreens() =>
    [
        new("Rechercher un départ", [RoleUtilisateur.Client],
            () => new PlaceholderView("Rechercher un départ", "module C"), 20),
        new("Mes réservations", [RoleUtilisateur.Client],
            () => new PlaceholderView("Mes réservations", "module C"), 21),
        new("Réservations", [RoleUtilisateur.Administrateur, RoleUtilisateur.Support],
            () => new PlaceholderView("Réservations", "module C"), 30)
    ];
}
