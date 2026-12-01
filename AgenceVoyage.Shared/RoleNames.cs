namespace AgenceVoyage.Shared;

// Noms des rôles pour protéger les routes du serveur :  [Authorize(Roles = RoleNames.Administrateur)]
// Ils sont identiques à ceux de l'énumération RoleUtilisateur (c'est le texte écrit dans le jeton).
public static class RoleNames
{
    public const string Client = nameof(RoleUtilisateur.Client);
    public const string Chauffeur = nameof(RoleUtilisateur.Chauffeur);
    public const string Controleur = nameof(RoleUtilisateur.Controleur);
    public const string Support = nameof(RoleUtilisateur.Support);
    public const string Comptable = nameof(RoleUtilisateur.Comptable);
    public const string Administrateur = nameof(RoleUtilisateur.Administrateur);

    // Plusieurs rôles à la fois : [Authorize(Roles = RoleNames.Personnel)]
    public const string Personnel = "Administrateur,Comptable,Controleur,Support,Chauffeur";
}
