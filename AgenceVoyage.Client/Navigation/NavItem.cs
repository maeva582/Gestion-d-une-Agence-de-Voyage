using System.Windows.Controls;
using AgenceVoyage.Shared;

namespace AgenceVoyage.Client.Navigation;

// Une entrée du menu : son titre, les rôles qui la voient et la façon de créer son écran.
public sealed record NavItem(
    string Title,
    RoleUtilisateur[] Roles,
    Func<UserControl> CreateView,
    int Order = 100);

// Chaque module crée UNE classe qui implémente cette interface :
// ses écrans apparaissent alors tout seuls dans le menu, sans modifier de fichier commun.
public interface IScreenProvider
{
    IEnumerable<NavItem> GetScreens();
}
