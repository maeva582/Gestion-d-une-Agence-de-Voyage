using AgenceVoyage.Shared.Paiements.Dtos;

namespace AgenceVoyage.Server.Paiements.Services;

/// <summary>
/// Garde en mémoire les paiements, les remboursements et les billets du module D,
/// comme le module C le fait pour ses réservations (en attendant les tables du membre A).
/// Un verrou protège les listes, car plusieurs requêtes peuvent arriver en même temps.
/// </summary>
public class RegistreFinances
{
    private readonly object _verrou = new();
    private readonly List<LignePaiementDto> _paiements = new();
    private readonly List<LigneRemboursementDto> _remboursements = new();
    private readonly List<BilletDto> _billets = new();

    public void AjouterPaiement(LignePaiementDto paiement)
    {
        lock (_verrou) _paiements.Add(paiement);
    }

    public void AjouterRemboursement(LigneRemboursementDto remboursement)
    {
        lock (_verrou) _remboursements.Add(remboursement);
    }

    public void AjouterBillets(IEnumerable<BilletDto> billets)
    {
        lock (_verrou) _billets.AddRange(billets);
    }

    /// <summary>Exécute une modification en étant seul à toucher aux listes.</summary>
    public void Modifier(Action action)
    {
        lock (_verrou) action();
    }

    public List<LignePaiementDto> Paiements()
    {
        lock (_verrou) return _paiements.OrderByDescending(p => p.Date).ToList();
    }

    public List<LigneRemboursementDto> Remboursements()
    {
        lock (_verrou) return _remboursements.OrderByDescending(r => r.Date).ToList();
    }

    public List<BilletDto> Billets()
    {
        lock (_verrou) return _billets.OrderBy(b => b.DateDepart).ThenBy(b => b.NomPassager).ToList();
    }

    public BilletDto? TrouverBillet(string numero)
    {
        lock (_verrou) return _billets.FirstOrDefault(b => b.Numero == numero);
    }

    public LignePaiementDto? DernierPaiement(int reservationId)
    {
        lock (_verrou) return _paiements.LastOrDefault(p => p.ReservationId == reservationId);
    }

    public bool ABillets(string referenceReservation)
    {
        lock (_verrou) return _billets.Any(b => b.ReferenceReservation == referenceReservation);
    }
}
