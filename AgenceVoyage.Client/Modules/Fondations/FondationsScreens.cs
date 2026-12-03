using AgenceVoyage.Client.Navigation;
using AgenceVoyage.Client.Views;
using AgenceVoyage.Shared;

namespace AgenceVoyage.Client.Modules.Fondations;

// Module A : accueil (tout le monde) et comptes (administrateur).
public sealed class FondationsScreens : IScreenProvider

{
    private static readonly RoleUtilisateur[] Tous = Enum.GetValues<RoleUtilisateur>();

    public IEnumerable<NavItem> GetScreens() =>
    [
        new("Accueil", Tous, () => new HomeView(), 0),
        new("Comptes et rôles", [RoleUtilisateur.Administrateur],
    () => new AccountsView(), 90),

    new("Comptes et rôles", [RoleUtilisateur.Administrateur],
    () => new AccountsView(), 90),
new("Journal des actions", [RoleUtilisateur.Administrateur],
    () => new AuditView(), 91)
    ];
    

    
}
