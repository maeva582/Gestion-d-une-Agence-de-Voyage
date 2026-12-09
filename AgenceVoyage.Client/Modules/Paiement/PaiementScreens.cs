using System.Windows.Controls;
using AgenceVoyage.Client.Navigation;
using AgenceVoyage.Client.ViewModels;
using AgenceVoyage.Client.Views;
using AgenceVoyage.Shared;

namespace AgenceVoyage.Client.Modules.Paiement;

// Module D (paiement, billets, finances) : les vrais écrans, branchés sur le menu de A.
public sealed class PaiementScreens : IScreenProvider
{
    public IEnumerable<NavItem> GetScreens() =>
    [
        new("Paiements", [RoleUtilisateur.Comptable, RoleUtilisateur.Administrateur],
            () => Ouvrir<ComptableView>(new ComptableViewModel(Api(), ongletInitial: 0)), 40),
        new("Remboursements", [RoleUtilisateur.Comptable, RoleUtilisateur.Administrateur],
            () => Ouvrir<ComptableView>(new ComptableViewModel(Api(), ongletInitial: 1)), 41),
        new("Valider les billets", [RoleUtilisateur.Controleur, RoleUtilisateur.Administrateur],
            () => Ouvrir<ControleView>(new ControleViewModel(Api())), 20),

        // Pas encore développés
        new("Rapports financiers", [RoleUtilisateur.Comptable, RoleUtilisateur.Administrateur],
            () => new PlaceholderView("Rapports financiers", "module D"), 42),
        new("Réclamations", [RoleUtilisateur.Support],
            () => new PlaceholderView("Réclamations", "module D"), 20)
    ];

    // Client HTTP du module, avec le jeton de la session de A.
    private static HttpFinancesApi Api() =>
        new(App.Api.BaseUrl, App.Session.Current?.AccessToken);

    // Crée la vue, lui donne son ViewModel puis charge ses données.
    private static UserControl Ouvrir<TVue>(ViewModelBase vm) where TVue : UserControl, new()
    {
        var vue = new TVue { DataContext = vm };

        if (vm is IPage page)
            _ = ChargerAsync(page);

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
