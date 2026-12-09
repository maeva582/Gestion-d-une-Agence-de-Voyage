using System.Reflection;
using AgenceVoyage.Shared;

namespace AgenceVoyage.Client.Navigation;

public static class NavRegistry
{
    // Cherche tous les IScreenProvider du projet et garde les écrans autorisés pour ce rôle.
    public static IReadOnlyList<NavItem> ForRole(RoleUtilisateur role) =>
        Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => typeof(IScreenProvider).IsAssignableFrom(t) && t is { IsInterface: false, IsAbstract: false })
            .Select(t => (IScreenProvider)Activator.CreateInstance(t)!)
            .SelectMany(p => p.GetScreens())
            .Where(item => item.Roles.Contains(role))
            .OrderBy(item => item.Order)
            .ThenBy(item => item.Title)
            .ToList();
}
