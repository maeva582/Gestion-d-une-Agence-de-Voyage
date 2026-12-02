using System.Windows.Controls;
using AgenceVoyage.Client.Navigation;
using AgenceVoyage.Client.Services;
using AgenceVoyage.Client.ViewModels;
using AgenceVoyage.Client.Views;
using AgenceVoyage.Shared;

namespace AgenceVoyage.Client.Modules.Reservation;

// Module C (réservation) : les vrais écrans, branchés sur le menu de A.
public sealed class ReservationScreens : IScreenProvider
{
    public IEnumerable<NavItem> GetScreens() =>
    [
        new("Rechercher un départ", [RoleUtilisateur.Client],
            () => Ouvrir<ReserverView>(new ReserverViewModel(Api())), 20),
        new("Mes réservations", [RoleUtilisateur.Client],
            () => Ouvrir<MesReservationsView>(new MesReservationsViewModel(Api())), 21),
        new("Liste d'attente", [RoleUtilisateur.Client],
            () => Ouvrir<ListeAttenteView>(new ListeAttenteViewModel(Api())), 22),
        new("Historique", [RoleUtilisateur.Client],
            () => Ouvrir<HistoriqueView>(new HistoriqueViewModel(Api())), 23),
        new("Avis et notes", [RoleUtilisateur.Client],
            () => Ouvrir<AvisView>(new AvisViewModel(Api())), 24),

        // Vue du personnel : pas encore développée
        new("Réservations", [RoleUtilisateur.Administrateur, RoleUtilisateur.Support],
            () => new PlaceholderView("Réservations", "module C"), 30)
    ];

    // Client HTTP du module, avec le jeton de la session de A.
    private static HttpReservationApi Api() =>
        new(App.Api.BaseUrl, App.Session.Current?.AccessToken);

    // Crée la vue, lui donne son ViewModel puis charge ses données.
    private static UserControl Ouvrir<TVue>(ViewModelBase vm) where TVue : UserControl, new()
    {
        var vue = new TVue { DataContext = vm };

        if (vm is IPage page)
        {
            _ = ChargerAsync(page);
        }

        return vue;
    }

    private static async Task ChargerAsync(IPage page)
    {
        try
        {
            await page.ChargerAsync();
        }
        catch
        {
            // Les ViewModels affichent déjà leurs erreurs ; on évite de planter l'application.
        }
    }
}
