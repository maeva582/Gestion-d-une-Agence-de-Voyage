namespace AgenceVoyage.Shared.Dtos;

// Formats pour la gestion des comptes par l'administrateur.

public sealed record AccountDto(
    Guid Id,
    string Nom,
    string Prenom,
    string Email,
    string Telephone,
    RoleUtilisateur Role,
    bool Actif,
    DateTime CreeLe);

public sealed record CreateEmployeeRequest(
    string Nom,
    string Prenom,
    string Email,
    string Telephone,
    RoleUtilisateur Role,
    string Password,
    string? NumPermis = null);

public sealed record ChangeRoleRequest(RoleUtilisateur Role);

public sealed record SetActiveRequest(bool Actif);
