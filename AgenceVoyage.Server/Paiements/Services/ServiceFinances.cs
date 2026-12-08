using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Paiements.Dtos;

namespace AgenceVoyage.Server.Paiements.Services;

/// <summary>
/// Cœur du module D côté serveur :
/// - suit l'état des réservations du module C pour mettre à jour les paiements
///   (réservation confirmée = paiement réussi, réservation expirée = paiement échoué) ;
/// - crée un billet avec QR code pour chaque passager quand le paiement est réussi ;
/// - gère les remboursements (validation, refus, versement) et la validation des billets.
/// </summary>
public class ServiceFinances
{
    private readonly RegistreFinances _registre;
    private readonly IStockageReservations _reservations;
    private readonly GenerateurBillet _generateur;
    private readonly ValidateurBillet _validateur;

    public ServiceFinances(RegistreFinances registre, IStockageReservations reservations,
        GenerateurBillet generateur, ValidateurBillet validateur)
    {
        _registre = registre;
        _reservations = reservations;
        _generateur = generateur;
        _validateur = validateur;
    }

    /// <summary>
    /// Les départs du module C ont un numéro (int) ; les billets utilisent un Guid,
    /// comme la base de données du membre A. Ce Guid est toujours le même pour un même départ.
    /// </summary>
    public static Guid GuidDuDepart(int departId) => new(departId, 0, 0, new byte[8]);

    // ------------------------------------------------------------------
    // Suivi des réservations du module C
    // ------------------------------------------------------------------

    public async Task SynchroniserAsync()
    {
        foreach (var paiement in _registre.Paiements())
        {
            var reservation = await _reservations.ObtenirAsync(paiement.ReservationId);
            if (reservation is null)
                continue;

            if (paiement.Statut == StatutPaiement.EnAttente)
            {
                switch (reservation.Statut)
                {
                    case StatutReservation.Confirmee:
                        _registre.Modifier(() =>
                        {
                            paiement.Statut = StatutPaiement.Reussi;
                            paiement.RefOperateur ??= $"SIM-MM-{Guid.NewGuid():N}"[..14].ToUpperInvariant();
                            paiement.Message = "Paiement confirmé.";
                        });
                        break;
                    case StatutReservation.Expiree:
                        _registre.Modifier(() =>
                        {
                            paiement.Statut = StatutPaiement.Echoue;
                            paiement.Message = "Délai de 30 minutes dépassé : réservation expirée.";
                        });
                        break;
                    case StatutReservation.Annulee:
                        _registre.Modifier(() =>
                        {
                            paiement.Statut = StatutPaiement.Echoue;
                            paiement.Message = "Réservation annulée avant le paiement.";
                        });
                        break;
                }
            }

            // Paiement réussi : un billet par passager (une seule fois)
            if (paiement.Statut == StatutPaiement.Reussi
                && reservation.Statut == StatutReservation.Confirmee
                && !_registre.ABillets(reservation.Reference))
            {
                var billets = reservation.Passagers.Select(p => _generateur.Generer(new DemandeBilletDto
                {
                    ReferenceReservation = reservation.Reference,
                    NomPassager = $"{p.Prenom} {p.Nom}".Trim(),
                    DepartId = GuidDuDepart(reservation.DepartId),
                    DateDepart = reservation.DateHeureDepart,
                    Trajet = $"{reservation.VilleDepart} → {reservation.VilleArrivee}",
                    NumeroSiege = p.SiegeId
                })).ToList();

                _registre.AjouterBillets(billets);
            }

            // Réservation annulée après paiement : ses billets ne sont plus valables
            if (reservation.Statut == StatutReservation.Annulee)
            {
                _registre.Modifier(() =>
                {
                    foreach (var billet in _registre.Billets()
                                 .Where(b => b.ReferenceReservation == reservation.Reference && b.Statut == StatutBillet.Valide))
                        billet.Statut = StatutBillet.Annule;
                });
            }
        }
    }

    // ------------------------------------------------------------------
    // Écran du comptable
    // ------------------------------------------------------------------

    public async Task<List<LignePaiementDto>> PaiementsAsync()
    {
        await SynchroniserAsync();
        return _registre.Paiements();
    }

    public async Task<List<LigneRemboursementDto>> RemboursementsAsync()
    {
        await SynchroniserAsync();
        return _registre.Remboursements();
    }

    public async Task<ResumeFinancesDto> ResumeAsync()
    {
        await SynchroniserAsync();
        var paiements = _registre.Paiements();
        var remboursements = _registre.Remboursements();

        return new ResumeFinancesDto
        {
            TotalEncaisseFcfa = paiements.Where(p => p.Statut == StatutPaiement.Reussi).Sum(p => p.MontantFcfa),
            TotalRembourseFcfa = remboursements.Where(r => r.Statut == StatutRemboursement.Effectue).Sum(r => r.MontantFcfa),
            PaiementsEnAttente = paiements.Count(p => p.Statut == StatutPaiement.EnAttente),
            RemboursementsAValider = remboursements.Count(r => r.Statut == StatutRemboursement.EnAttente)
        };
    }

    /// <summary>Accepter un remboursement en attente. Au-delà de 50 000 FCFA : administrateur seulement.</summary>
    public ResultatActionDto ValiderRemboursement(Guid id, bool estAdministrateur) =>
        ChangerRemboursement(id, r =>
        {
            if (r.Statut != StatutRemboursement.EnAttente)
                return "Ce remboursement n'est pas en attente.";
            if (r.NecessiteValidationAdmin && !estAdministrateur)
                return "Au-delà de 50 000 FCFA, seul l'administrateur peut valider.";

            r.Statut = StatutRemboursement.Valide;
            return null;
        }, "Remboursement validé : il peut être versé.");

    public ResultatActionDto RefuserRemboursement(Guid id, bool estAdministrateur) =>
        ChangerRemboursement(id, r =>
        {
            if (r.Statut != StatutRemboursement.EnAttente)
                return "Ce remboursement n'est pas en attente.";
            if (r.NecessiteValidationAdmin && !estAdministrateur)
                return "Au-delà de 50 000 FCFA, seul l'administrateur peut refuser.";

            r.Statut = StatutRemboursement.Refuse;
            return null;
        }, "Remboursement refusé.");

    /// <summary>Le comptable a rendu l'argent au client.</summary>
    public ResultatActionDto MarquerVerse(Guid id) =>
        ChangerRemboursement(id, r =>
        {
            if (r.Statut != StatutRemboursement.Valide)
                return "Seul un remboursement validé peut être versé.";

            r.Statut = StatutRemboursement.Effectue;
            return null;
        }, "Remboursement versé au client.");

    private ResultatActionDto ChangerRemboursement(Guid id, Func<LigneRemboursementDto, string?> regle, string messageSucces)
    {
        string? erreur = "Remboursement introuvable.";

        _registre.Modifier(() =>
        {
            var remboursement = _registre.Remboursements().FirstOrDefault(r => r.Id == id);
            if (remboursement is not null)
                erreur = regle(remboursement);
        });

        return new ResultatActionDto { Succes = erreur is null, Message = erreur ?? messageSucces };
    }

    // ------------------------------------------------------------------
    // Écran du contrôleur
    // ------------------------------------------------------------------

    public async Task<List<BilletDto>> BilletsAsync()
    {
        await SynchroniserAsync();
        return _registre.Billets();
    }

    public ResultatValidationBilletDto ValiderBillet(ValiderBilletRequeteDto requete)
    {
        string saisie = requete.CodeOuNumero?.Trim() ?? string.Empty;
        Guid depart = requete.DepartId ?? Guid.Empty;
        ResultatValidationBilletDto resultat = new();

        _registre.Modifier(() =>
        {
            resultat = saisie.StartsWith(GenerateurBillet.VersionQr + "|")
                ? _validateur.ValiderQr(saisie, depart, _registre.TrouverBillet)
                : _validateur.ValiderNumero(saisie, depart, _registre.TrouverBillet);
        });

        return resultat;
    }

    public byte[]? ImageQr(string numero)
    {
        var billet = _registre.TrouverBillet(numero);
        return billet is null ? null : ImageQrCode.EnPng(billet.CodeQr);
    }
}
