using AgenceVoyage.Server.Data.Entities;
using AgenceVoyage.Shared.Dtos;

namespace AgenceVoyage.Server.Services;

public static class UserMapping
{
    // Transforme un utilisateur de la base en objet envoyé au client (sans le mot de passe).
    public static UserDto ToDto(this Utilisateur u) =>
        new(u.Id, u.Nom, u.Prenom, u.Email, u.Telephone, u.Role, u.Langue);
}
