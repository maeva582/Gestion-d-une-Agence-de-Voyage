namespace AgenceVoyage.Server.Reservations.Services;

/// <summary>Un siège bloqué (en attente de paiement) ou confirmé (payé) pour un départ.</summary>
public class BlocageSiege
{
    public int DepartId { get; set; }
    public int SiegeId { get; set; }
    public int ClientId { get; set; }
    public DateTime ExpireLe { get; set; }
    public bool EstConfirme { get; set; }
}

/// <summary>
/// Là où les blocages sont enregistrés. Aujourd'hui : une version en mémoire.
/// Plus tard : une version base de données (table fournie par le Membre A).
/// </summary>
public interface IStockageBlocages
{
    /// <summary>Blocages actifs d'un départ : confirmés, ou non confirmés et pas encore expirés.</summary>
    Task<IReadOnlyList<BlocageSiege>> ListerActifsAsync(int departId, DateTime maintenant);

    /// <summary>
    /// Bloque tous les sièges ou aucun. Retourne la liste des sièges en conflit :
    /// vide = tout a été bloqué.
    /// </summary>
    Task<IReadOnlyList<int>> TenterBloquerAsync(int departId, int clientId,
        IReadOnlyCollection<int> siegeIds, DateTime maintenant, DateTime expireLe);

    /// <summary>Passe les sièges à « confirmé » si le client les bloque toujours. Tout ou rien.</summary>
    Task<bool> ConfirmerAsync(int departId, int clientId,
        IReadOnlyCollection<int> siegeIds, DateTime maintenant);

    /// <summary>Libère les sièges de ce client (annulation).</summary>
    Task LibererAsync(int departId, int clientId, IReadOnlyCollection<int> siegeIds);

    /// <summary>Supprime les blocages expirés non confirmés. Retourne leur nombre.</summary>
    Task<int> PurgerExpiresAsync(DateTime maintenant);
}