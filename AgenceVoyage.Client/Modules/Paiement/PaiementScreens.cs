using AgenceVoyage.Client.Navigation;
using AgenceVoyage.Client.Views;
using AgenceVoyage.Shared;

namespace AgenceVoyage.Client.Modules.Paiement;

// Module D (paiement, billets, finances) : remplacer chaque PlaceholderView par le vrai écran.
public sealed class PaiementScreens : IScreenProvider
{
    public IEnumerable<NavItem> GetScreens() =>
    [
        new("Paiements", [RoleUtilisateur.Comptable, RoleUtilisateur.Administrateur],
            () => new PlaceholderView("Paiements", "module D"), 40),
        new("Remboursements", [RoleUtilisateur.Comptable, RoleUtilisateur.Administrateur],
            () => new PlaceholderView("Remboursements", "module D"), 41),
        new("Rapports financiers", [RoleUtilisateur.Comptable, RoleUtilisateur.Administrateur],
            () => new PlaceholderView("Rapports financiers", "module D"), 42),
        new("Valider les billets", [RoleUtilisateur.Controleur],
            () => new PlaceholderView("Valider les billets", "module D"), 20),
        new("Réclamations", [RoleUtilisateur.Support],
            () => new PlaceholderView("Réclamations", "module D"), 20)
    ];
}
