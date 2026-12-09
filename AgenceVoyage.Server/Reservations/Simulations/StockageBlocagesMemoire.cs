using AgenceVoyage.Server.Reservations.Services;

namespace AgenceVoyage.Server.Reservations.Simulations;

/// <summary>
/// Stockage des blocages en mémoire, en attendant la table du Membre A.
/// Le mot-clé lock garantit qu'un seul client à la fois modifie la liste :
/// deux clients ne peuvent donc pas bloquer le même siège simultanément.
/// </summary>
public class StockageBlocagesMemoire : IStockageBlocages
{
    private readonly object _verrou = new();
    private readonly List<BlocageSiege> _blocages = new();

    private static bool EstActif(BlocageSiege blocage, DateTime maintenant) =>
        blocage.EstConfirme || blocage.ExpireLe > maintenant;

    public Task<IReadOnlyList<BlocageSiege>> ListerActifsAsync(int departId, DateTime maintenant)
    {
        lock (_verrou)
        {
            IReadOnlyList<BlocageSiege> actifs = _blocages
                .Where(b => b.DepartId == departId && EstActif(b, maintenant))
                .Select(b => new BlocageSiege
                {
                    DepartId = b.DepartId,
                    SiegeId = b.SiegeId,
                    ClientId = b.ClientId,
                    ExpireLe = b.ExpireLe,
                    EstConfirme = b.EstConfirme
                })
                .ToList();

            return Task.FromResult(actifs);
        }
    }

    public Task<IReadOnlyList<int>> TenterBloquerAsync(int departId, int clientId,
        IReadOnlyCollection<int> siegeIds, DateTime maintenant, DateTime expireLe)
    {
        lock (_verrou)
        {
            // 1. On cherche les conflits : siège confirmé, ou bloqué par un autre client
            var conflits = new List<int>();

            foreach (int siegeId in siegeIds)
            {
                var existant = _blocages.FirstOrDefault(b =>
                    b.DepartId == departId && b.SiegeId == siegeId && EstActif(b, maintenant));

                if (existant is not null && (existant.EstConfirme || existant.ClientId != clientId))
                    conflits.Add(siegeId);
            }

            if (conflits.Count > 0)
                return Task.FromResult<IReadOnlyList<int>>(conflits);

            // 2. Aucun conflit : on bloque tous les sièges.
            // Les anciennes lignes restantes sont expirées ou appartiennent déjà à ce client.
            foreach (int siegeId in siegeIds)
            {
                _blocages.RemoveAll(b => b.DepartId == departId && b.SiegeId == siegeId);

                _blocages.Add(new BlocageSiege
                {
                    DepartId = departId,
                    SiegeId = siegeId,
                    ClientId = clientId,
                    ExpireLe = expireLe,
                    EstConfirme = false
                });
            }

            return Task.FromResult<IReadOnlyList<int>>(new List<int>());
        }
    }

    public Task<bool> ConfirmerAsync(int departId, int clientId,
        IReadOnlyCollection<int> siegeIds, DateTime maintenant)
    {
        lock (_verrou)
        {
            if (siegeIds.Count == 0)
                return Task.FromResult(false);

            var aConfirmer = new List<BlocageSiege>();

            foreach (int siegeId in siegeIds)
            {
                var blocage = _blocages.FirstOrDefault(b =>
                    b.DepartId == departId && b.SiegeId == siegeId && b.ClientId == clientId
                    && !b.EstConfirme && b.ExpireLe > maintenant);

                // Un seul siège n'est plus bloqué par ce client : on ne confirme rien
                if (blocage is null)
                    return Task.FromResult(false);

                aConfirmer.Add(blocage);
            }

            foreach (var blocage in aConfirmer)
                blocage.EstConfirme = true;

            return Task.FromResult(true);
        }
    }

    public Task LibererAsync(int departId, int clientId, IReadOnlyCollection<int> siegeIds)
    {
        lock (_verrou)
        {
            _blocages.RemoveAll(b =>
                b.DepartId == departId && b.ClientId == clientId && siegeIds.Contains(b.SiegeId));
        }

        return Task.CompletedTask;
    }

    public Task<int> PurgerExpiresAsync(DateTime maintenant)
    {
        lock (_verrou)
        {
            int supprimes = _blocages.RemoveAll(b => !b.EstConfirme && b.ExpireLe <= maintenant);
            return Task.FromResult(supprimes);
        }
    }
}