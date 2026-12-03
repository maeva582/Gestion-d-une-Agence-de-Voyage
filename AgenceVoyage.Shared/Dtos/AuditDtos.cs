namespace AgenceVoyage.Shared.Dtos;

// Une ligne du journal des actions.
public sealed record AuditEntryDto(
    Guid Id,
    DateTime DateHeure,
    string Utilisateur,
    string Action,
    string Entite,
    string? EntiteId,
    string? Details);
