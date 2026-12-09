using AgenceVoyage.Server.Reservations.Models;
using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Server.Reservations.Simulations;

/// <summary>Liste d'attente en mémoire, en attendant les tables du Membre A.</summary>
public class StockageListeAttenteMemoire : IStockageListeAttente
{
    private readonly object _verrou = new();
    private readonly List<InscriptionListeAttente> _inscriptions = new();
    private int _prochainId = 1;

    public Task<InscriptionListeAttente> AjouterAsync(InscriptionListeAttente inscription)
    {
        lock (_verrou)
        {
            inscription.Id = _prochainId++;
            _inscriptions.Add(inscription);
            return Task.FromResult(inscription);
        }
    }

    public Task<InscriptionListeAttente?> ObtenirAsync(int id)
    {
        lock (_verrou)
        {
            return Task.FromResult(_inscriptions.FirstOrDefault(i => i.Id == id));
        }
    }

    public Task<IReadOnlyList<InscriptionListeAttente>> ListerParClientAsync(int clientId)
    {
        lock (_verrou)
        {
            IReadOnlyList<InscriptionListeAttente> liste = _inscriptions.Where(i => i.ClientId == clientId).ToList();
            return Task.FromResult(liste);
        }
    }

    public Task<IReadOnlyList<InscriptionListeAttente>> ListerEnAttenteParDepartAsync(int departId)
    {
        lock (_verrou)
        {
            IReadOnlyList<InscriptionListeAttente> liste = _inscriptions
                .Where(i => i.DepartId == departId && i.Statut == StatutListeAttente.EnAttente)
                .ToList();
            return Task.FromResult(liste);
        }
    }

    public Task MettreAJourAsync(InscriptionListeAttente inscription)
    {
        lock (_verrou)
        {
            int index = _inscriptions.FindIndex(i => i.Id == inscription.Id);
            if (index >= 0)
                _inscriptions[index] = inscription;

            return Task.CompletedTask;
        }
    }
}

/// <summary>Avis en mémoire.</summary>
public class StockageAvisMemoire : IStockageAvis
{
    private readonly object _verrou = new();
    private readonly List<Avis> _avis = new();
    private int _prochainId = 1;

    public Task<Avis> AjouterAsync(Avis avis)
    {
        lock (_verrou)
        {
            avis.Id = _prochainId++;
            _avis.Add(avis);
            return Task.FromResult(avis);
        }
    }

    public Task<IReadOnlyList<Avis>> ListerParClientAsync(int clientId)
    {
        lock (_verrou)
        {
            IReadOnlyList<Avis> liste = _avis.Where(a => a.ClientId == clientId).ToList();
            return Task.FromResult(liste);
        }
    }

    public Task<Avis?> ObtenirParReservationAsync(int reservationId)
    {
        lock (_verrou)
        {
            return Task.FromResult(_avis.FirstOrDefault(a => a.ReservationId == reservationId));
        }
    }
}

/// <summary>Passagers fréquents en mémoire.</summary>
public class StockagePassagersFrequentsMemoire : IStockagePassagersFrequents
{
    private readonly object _verrou = new();
    private readonly List<PassagerFrequent> _passagers = new();
    private int _prochainId = 1;

    public Task<PassagerFrequent> AjouterAsync(PassagerFrequent passager)
    {
        lock (_verrou)
        {
            passager.Id = _prochainId++;
            _passagers.Add(passager);
            return Task.FromResult(passager);
        }
    }

    public Task<IReadOnlyList<PassagerFrequent>> ListerParClientAsync(int clientId)
    {
        lock (_verrou)
        {
            IReadOnlyList<PassagerFrequent> liste = _passagers.Where(p => p.ClientId == clientId).ToList();
            return Task.FromResult(liste);
        }
    }

    public Task<bool> SupprimerAsync(int clientId, int id)
    {
        lock (_verrou)
        {
            int supprimes = _passagers.RemoveAll(p => p.Id == id && p.ClientId == clientId);
            return Task.FromResult(supprimes > 0);
        }
    }
}
