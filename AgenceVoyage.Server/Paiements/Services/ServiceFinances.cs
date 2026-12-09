using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Paiements.Dtos;
using AgenceVoyage.Shared.Paiements.Enums;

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
    private readonly IPasserellePaiement? _passerelle;
    private readonly IConfirmationReservation? _confirmation;

    public ServiceFinances(RegistreFinances registre, IStockageReservations reservations,
        GenerateurBillet generateur, ValidateurBillet validateur,
        IPasserellePaiement? passerelle = null, IConfirmationReservation? confirmation = null)
    {
        _passerelle = passerelle;
        _confirmation = confirmation;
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
                            paiement.Mode ??= ModeEncaissement.MobileMoney;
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
    // Encaissement au guichet
    // ------------------------------------------------------------------

    /// <summary>
    /// Le guichetier encaisse une réservation en attente (espèces, Mobile Money ou carte).
    /// Si l'encaissement réussit, la réservation est confirmée (module C) et les billets sont créés.
    /// </summary>
    public async Task<ResultatActionDto> EncaisserAsync(int reservationId, EncaisserRequeteDto requete)
    {
        var paiement = _registre.DernierPaiement(reservationId);
        if (paiement is null)
            return Echec("Aucun paiement pour cette réservation.");
        if (paiement.Statut != StatutPaiement.EnAttente)
            return Echec("Ce paiement n'est plus en attente.");
        if (_confirmation is null || _passerelle is null)
            return Echec("Le module réservation n'est pas disponible.");

        var reservation = await _reservations.ObtenirAsync(reservationId);
        if (reservation is null || reservation.Statut != StatutReservation.EnAttente)
        {
            await SynchroniserAsync();
            return Echec("La réservation n'est plus en attente (expirée ou annulée).");
        }

        // 1. Encaisser l'argent
        string reference;
        string detail;

        if (requete.Mode == ModeEncaissement.Especes)
        {
            if (requete.MontantRecuFcfa is int recu && recu < paiement.MontantFcfa)
                return Echec($"Montant reçu insuffisant : il faut {paiement.MontantFcfa} FCFA.");

            reference = $"ESP-{Guid.NewGuid():N}"[..12].ToUpperInvariant();
            int monnaie = (requete.MontantRecuFcfa ?? paiement.MontantFcfa) - paiement.MontantFcfa;
            detail = monnaie > 0 ? $"Espèces. Monnaie à rendre : {monnaie} FCFA." : "Espèces.";
        }
        else
        {
            var reponse = await _passerelle.DemanderPaiementAsync(new DemandePaiementDto
            {
                ReferenceReservation = paiement.ReferenceReservation,
                MontantFcfa = paiement.MontantFcfa,
                Mode = requete.Mode == ModeEncaissement.Carte ? ModePaiement.Carte : ModePaiement.MobileMoney,
                Telephone = requete.Telephone,
                NumeroCarte = requete.NumeroCarte,
                ExpireLe = reservation.ExpireLe
            });

            if (reponse.Statut != StatutPaiement.Reussi)
                return Echec(reponse.Message);

            reference = reponse.RefOperateur ?? "—";
            detail = requete.Mode == ModeEncaissement.Carte ? "Carte bancaire." : "Mobile Money.";
        }

        // 2. Confirmer la réservation dans le module C
        var (confirmee, message) = await _confirmation.ConfirmerAsync(reservationId);

        _registre.Modifier(() =>
        {
            paiement.Statut = StatutPaiement.Reussi;
            paiement.Mode = requete.Mode;
            paiement.RefOperateur = reference;
            paiement.Message = confirmee ? $"Encaissé au guichet. {detail}" : "Encaissé, mais la réservation avait expiré.";
        });

        if (!confirmee)
        {
            // L'argent a été pris mais les sièges sont perdus : on rembourse tout
            bool validationAdmin = paiement.MontantFcfa > CalculateurRemboursement.SeuilValidationAdminFcfa;
            _registre.AjouterRemboursement(new LigneRemboursementDto
            {
                Id = Guid.NewGuid(),
                ReservationId = reservationId,
                ReferenceReservation = paiement.ReferenceReservation,
                MontantFcfa = paiement.MontantFcfa,
                Motif = "Réservation expirée au moment de l'encaissement",
                Statut = validationAdmin ? StatutRemboursement.EnAttente : StatutRemboursement.Valide,
                NecessiteValidationAdmin = validationAdmin,
                Date = DateTime.Now
            });
            return Echec($"{message} Un remboursement intégral a été créé.");
        }

        // 3. Créer les billets
        await SynchroniserAsync();
        int nbBillets = _registre.Billets().Count(b => b.ReferenceReservation == paiement.ReferenceReservation);

        return new ResultatActionDto
        {
            Succes = true,
            Message = $"Paiement encaissé. {detail} {nbBillets} billet(s) prêt(s) à imprimer."
        };
    }

    /// <summary>Billets d'une réservation, pour l'impression.</summary>
    public List<BilletDto> BilletsDeLaReservation(int reservationId)
    {
        var paiement = _registre.DernierPaiement(reservationId);
        return paiement is null
            ? new List<BilletDto>()
            : _registre.Billets().Where(b => b.ReferenceReservation == paiement.ReferenceReservation).ToList();
    }

    private static ResultatActionDto Echec(string message) => new() { Succes = false, Message = message };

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
