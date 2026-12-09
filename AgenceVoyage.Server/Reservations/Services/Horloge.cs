namespace AgenceVoyage.Server.Reservations.Services;

/// <summary>
/// Donne l'heure actuelle. En passant par cette interface plutôt que par DateTime.Now,
/// les tests peuvent fixer l'heure (par exemple pour vérifier l'expiration après 30 minutes
/// sans attendre 30 minutes).
/// </summary>
public interface IHorloge
{
    DateTime Maintenant { get; }
}

/// <summary>La vraie horloge : l'heure locale du serveur.</summary>
public class HorlogeSysteme : IHorloge
{
    public DateTime Maintenant => DateTime.Now;
}