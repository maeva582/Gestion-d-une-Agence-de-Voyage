using AgenceVoyage.Shared;
using AgenceVoyage.Server.Reservations.Models;
using AgenceVoyage.Server.Reservations.Validations;
using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Enums;
using AgenceVoyage.Shared.Reservations.Regles;

namespace AgenceVoyage.Server.Reservations.Services;

/// <summary>
/// Crée et suit les réservations : de la demande du client jusqu'à la confirmation
/// du paiement (module D), l'expiration, la modification ou l'annulation.
/// </summary>
public class ServiceReservations
{
    /// <summary>Poids maximum d'un bagage en soute. À confirmer avec l'équipe.</summary>
    public const int PoidsMaxSouteKg = 30;

    /// <summary>En dessous de ce nombre d'heures avant le départ, les sièges ne peuvent plus être modifiés.</summary>
    public const int HeuresMinModification = 12;

    private readonly IDepartService _departService;
    private readonly IPromotionService _promotionService;
    private readonly IContexteUtilisateur _contexte;
    private readonly IPaiementService _paiementService;
    private readonly ServiceSieges _serviceSieges;
    private readonly IStockageReservations _stockage;
    private readonly IHorloge _horloge;
    private readonly IRemboursementService? _remboursementService;
    private readonly ServiceListeAttente? _listeAttente;

    private readonly CalculateurPrix _calculateur = new();
    private readonly CalculateurRemboursement _calculateurRemboursement = new();
    private readonly ValidateurPassagers _validateurPassagers = new();

    public ServiceReservations(
        IDepartService departService,
        IPromotionService promotionService,
        IContexteUtilisateur contexte,
        IPaiementService paiementService,
        ServiceSieges serviceSieges,
        IStockageReservations stockage,
        IHorloge horloge,
        IRemboursementService? remboursementService = null,
        ServiceListeAttente? listeAttente = null)
    {
        _departService = departService;
        _promotionService = promotionService;
        _contexte = contexte;
        _paiementService = paiementService;
        _serviceSieges = serviceSieges;
        _stockage = stockage;
        _horloge = horloge;
        _remboursementService = remboursementService;
        _listeAttente = listeAttente;
    }

    // ------------------------------------------------------------------
    // Aperçu du prix (écran récapitulatif, avant la création)
    // ------------------------------------------------------------------

    public async Task<ResultatApercuPrixDto> ApercuPrixAsync(CreerReservationDto demande)
    {
        ArgumentNullException.ThrowIfNull(demande);

        var resultat = new ResultatApercuPrixDto();
        var erreurs = resultat.Erreurs;

        var passagersDemande = demande.Passagers ?? new List<PassagerDemandeDto>();
        var passagersDto = passagersDemande
            .Select(p => new PassagerDto { Nom = p.Nom, Prenom = p.Prenom, Age = p.Age })
            .ToList();

        var validation = _validateurPassagers.Valider(passagersDto);
        if (!validation.EstValide)
        {
            erreurs.AddRange(validation.Erreurs);
            return resultat;
        }

        for (int i = 0; i < passagersDemande.Count; i++)
        {
            var passager = passagersDemande[i];
            if (passager.BagageSoute)
            {
                if (passager.PoidsSouteKg <= 0)
                    erreurs.Add($"Passager {i + 1} : indiquez le poids du bagage en soute.");
                else if (passager.PoidsSouteKg > PoidsMaxSouteKg)
                    erreurs.Add($"Passager {i + 1} : le bagage en soute ne peut pas dépasser {PoidsMaxSouteKg} kg.");
            }
        }

        if (erreurs.Count > 0)
            return resultat;

        var depart = await _departService.ObtenirAsync(demande.DepartId);
        if (depart is null)
        {
            erreurs.Add("Ce départ n'existe pas.");
            return resultat;
        }

        int pourcentagePromo = 0;
        if (!string.IsNullOrWhiteSpace(demande.CodePromo))
        {
            var promotion = await _promotionService.ValiderCodeAsync(demande.CodePromo);
            if (promotion is null)
            {
                erreurs.Add("Code promotionnel invalide ou expiré.");
                return resultat;
            }

            pourcentagePromo = promotion.Pourcentage;
        }

        resultat.Prix = _calculateur.Calculer(new DemandePrixDto
        {
            TarifAdulteFcfa = depart.TarifAdulteFcfa,
            PourcentagePromo = pourcentagePromo,
            Passagers = passagersDemande.Select((p, i) => new PassagerPrixDto
            {
                Categorie = passagersDto[i].Categorie,
                PoidsSouteKg = p.BagageSoute ? p.PoidsSouteKg : 0
            }).ToList()
        });

        return resultat;
    }

    // ------------------------------------------------------------------
    // Création
    // ------------------------------------------------------------------

    public async Task<ResultatCreationReservationDto> CreerAsync(CreerReservationDto demande)
    {
        ArgumentNullException.ThrowIfNull(demande);

        var resultat = new ResultatCreationReservationDto();
        var erreurs = resultat.Erreurs;

        // 1. Client connecté ?
        if (_contexte.ClientId is not int clientId)
        {
            erreurs.Add("Vous devez être connecté pour réserver.");
            return resultat;
        }

        // 2. Règles sur les passagers (noms, âges, adultes et bébés)
        var passagersDemande = demande.Passagers ?? new List<PassagerDemandeDto>();
        var passagersDto = passagersDemande
            .Select(p => new PassagerDto { Nom = p.Nom, Prenom = p.Prenom, Age = p.Age })
            .ToList();

        var validation = _validateurPassagers.Valider(passagersDto);
        if (!validation.EstValide)
        {
            erreurs.AddRange(validation.Erreurs);
            return resultat;
        }

        // 3. Bagages et sièges, passager par passager
        var siegeIds = new List<int>();

        for (int i = 0; i < passagersDemande.Count; i++)
        {
            var passager = passagersDemande[i];
            int numero = i + 1;
            var categorie = passagersDto[i].Categorie;

            if (passager.BagageSoute)
            {
                if (passager.PoidsSouteKg <= 0)
                    erreurs.Add($"Passager {numero} : indiquez le poids du bagage en soute.");
                else if (passager.PoidsSouteKg > PoidsMaxSouteKg)
                    erreurs.Add($"Passager {numero} : le bagage en soute ne peut pas dépasser {PoidsMaxSouteKg} kg.");
            }

            if (RegleCategorie.NecessiteSiege(categorie))
            {
                if (passager.SiegeId is null)
                    erreurs.Add($"Passager {numero} : choisissez un siège.");
                else
                    siegeIds.Add(passager.SiegeId.Value);
            }
            else if (passager.SiegeId is not null)
            {
                erreurs.Add($"Passager {numero} : un bébé voyage sur les genoux d'un adulte, il n'a pas de siège.");
            }
        }

        if (siegeIds.Distinct().Count() != siegeIds.Count)
            erreurs.Add("Un même siège ne peut pas être attribué à deux passagers.");

        if (erreurs.Count > 0)
            return resultat;

        // 4. Le départ existe-t-il et n'est-il pas déjà parti ?
        var maintenant = _horloge.Maintenant;
        var depart = await _departService.ObtenirAsync(demande.DepartId);

        if (depart is null)
        {
            erreurs.Add("Ce départ n'existe pas.");
            return resultat;
        }

        if (depart.DateHeureDepart <= maintenant)
        {
            erreurs.Add("Ce départ est déjà parti.");
            return resultat;
        }

        // 5. Code promo éventuel (module A)
        int pourcentagePromo = 0;
        string? codePromo = null;

        if (!string.IsNullOrWhiteSpace(demande.CodePromo))
        {
            var promotion = await _promotionService.ValiderCodeAsync(demande.CodePromo);

            if (promotion is null)
            {
                erreurs.Add("Code promotionnel invalide ou expiré.");
                return resultat;
            }

            pourcentagePromo = promotion.Pourcentage;
            codePromo = promotion.Code;
        }

        // 6. Calcul du prix
        var prix = _calculateur.Calculer(new DemandePrixDto
        {
            TarifAdulteFcfa = depart.TarifAdulteFcfa,
            PourcentagePromo = pourcentagePromo,
            Passagers = passagersDemande.Select((p, i) => new PassagerPrixDto
            {
                Categorie = passagersDto[i].Categorie,
                PoidsSouteKg = p.BagageSoute ? p.PoidsSouteKg : 0
            }).ToList()
        });

        // 7. Blocage des sièges pour 30 minutes (tout ou rien)
        var blocage = await _serviceSieges.BloquerAsync(depart.Id, clientId, siegeIds);

        if (!blocage.Succes)
        {
            erreurs.AddRange(blocage.Erreurs);
            return resultat;
        }

        // 8. Création de la réservation, en attente de paiement
        var reservation = new Reservation
        {
            ClientId = clientId,
            DepartId = depart.Id,
            Statut = StatutReservation.EnAttente,
            DateCreation = maintenant,
            ExpireLe = blocage.ExpireLe!.Value,
            NomLigne = depart.NomLigne,
            VilleDepart = depart.VilleDepart,
            VilleArrivee = depart.VilleArrivee,
            DateHeureDepart = depart.DateHeureDepart,
            TypeDeBus = depart.TypeDeBus,
            TarifAdulteFcfa = depart.TarifAdulteFcfa,
            CodePromo = prix.TypeRemise == TypeRemise.CodePromo ? codePromo : null,
            TypeRemise = prix.TypeRemise,
            PourcentageRemise = prix.PourcentageRemise,
            MontantBilletsFcfa = prix.SousTotalBilletsFcfa,
            MontantRemiseFcfa = prix.MontantRemiseFcfa,
            MontantSupplementsFcfa = prix.TotalSupplementsFcfa,
            MontantTotalFcfa = prix.TotalFcfa,
            Passagers = passagersDemande.Select((p, i) => new PassagerReservation
            {
                Nom = p.Nom.Trim(),
                Prenom = p.Prenom.Trim(),
                Age = p.Age,
                Categorie = passagersDto[i].Categorie,
                SiegeId = p.SiegeId,
                BagageCabine = p.BagageCabine,
                BagageSoute = p.BagageSoute,
                PoidsSouteKg = p.BagageSoute ? p.PoidsSouteKg : 0,
                TarifFcfa = prix.Lignes[i].TarifFcfa,
                KgSupplementaires = prix.Lignes[i].KgSupplementaires,
                SupplementBagagesFcfa = prix.Lignes[i].SupplementBagagesFcfa
            }).ToList()
        };

        await _stockage.AjouterAsync(reservation);

        // 9. Demande de paiement au module D
        var paiement = await _paiementService.DemanderPaiementAsync(new DemandePaiementDto
        {
            ReservationId = reservation.Id,
            Reference = reservation.Reference,
            ClientId = clientId,
            MontantFcfa = reservation.MontantTotalFcfa,
            ExpireLe = reservation.ExpireLe
        });

        if (!paiement.Acceptee)
        {
            // Le paiement ne peut pas être lancé : on annule tout et on libère les sièges
            await _serviceSieges.LibererAsync(depart.Id, clientId, siegeIds);

            reservation.Statut = StatutReservation.Annulee;
            reservation.DateAnnulation = maintenant;
            await _stockage.MettreAJourAsync(reservation);

            erreurs.Add($"Le paiement n'a pas pu être lancé : {paiement.Message}");
            return resultat;
        }

        resultat.Reservation = VersDto(reservation);
        return resultat;
    }

    // ------------------------------------------------------------------
    // Confirmation du paiement et expiration
    // ------------------------------------------------------------------

    /// <summary>
    /// Appelée par le module D quand le paiement est confirmé.
    /// La réservation n'est confirmée que si les sièges sont toujours bloqués pour ce client.
    /// </summary>
    public async Task<ResultatOperationDto> ConfirmerPaiementAsync(int reservationId)
    {
        var reservation = await _stockage.ObtenirAsync(reservationId);

        if (reservation is null)
            return Echec("Réservation introuvable.");

        // Si D envoie deux fois la confirmation, la seconde ne change rien
        if (reservation.Statut == StatutReservation.Confirmee)
            return new ResultatOperationDto { Succes = true, Message = "Réservation déjà confirmée." };

        if (reservation.Statut != StatutReservation.EnAttente)
            return Echec($"La réservation est « {reservation.Statut} » : elle ne peut plus être confirmée.");

        bool sieges = await _serviceSieges.ConfirmerAsync(reservation.DepartId, reservation.ClientId, reservation.SiegeIds);

        if (!sieges)
        {
            reservation.Statut = StatutReservation.Expiree;
            await _stockage.MettreAJourAsync(reservation);

            return Echec("Le délai de 30 minutes est dépassé : la réservation a expiré. Le paiement doit être remboursé par le module D.");
        }

        reservation.Statut = StatutReservation.Confirmee;
        reservation.DateConfirmation = _horloge.Maintenant;
        await _stockage.MettreAJourAsync(reservation);

        return new ResultatOperationDto { Succes = true, Message = "Réservation confirmée." };
    }

    /// <summary>
    /// Passe à « Expirée » les réservations dont le délai de paiement est dépassé.
    /// Leurs sièges sont déjà redevenus libres (un blocage expiré ne compte plus).
    /// À lancer régulièrement par une tâche de fond. Retourne le nombre de réservations expirées.
    /// </summary>
    public async Task<int> ExpirerReservationsAsync()
    {
        var maintenant = _horloge.Maintenant;
        var enAttente = await _stockage.ListerEnAttenteAsync();
        var departsLiberes = new HashSet<int>();
        int expirees = 0;

        foreach (var reservation in enAttente.Where(r => r.ExpireLe <= maintenant))
        {
            reservation.Statut = StatutReservation.Expiree;
            await _stockage.MettreAJourAsync(reservation);
            departsLiberes.Add(reservation.DepartId);
            expirees++;
        }

        await _serviceSieges.PurgerExpiresAsync();
        await NotifierListeAttenteAsync(departsLiberes);
        return expirees;
    }

    // ------------------------------------------------------------------
    // Consultation
    // ------------------------------------------------------------------

    /// <summary>Une réservation du client connecté (null si elle n'existe pas ou n'est pas à lui).</summary>
    public async Task<ReservationDto?> ObtenirAsync(int reservationId)
    {
        if (_contexte.ClientId is not int clientId)
            return null;

        await ExpirerReservationsAsync();

        var reservation = await _stockage.ObtenirAsync(reservationId);

        if (reservation is null || reservation.ClientId != clientId)
            return null;

        return VersDto(reservation);
    }

    /// <summary>Les réservations du client connecté, de la plus récente à la plus ancienne.</summary>
    public async Task<IReadOnlyList<ReservationDto>> ListerMesReservationsAsync()
    {
        if (_contexte.ClientId is not int clientId)
            return new List<ReservationDto>();

        await ExpirerReservationsAsync();

        var reservations = await _stockage.ListerParClientAsync(clientId);

        return reservations
            .OrderByDescending(r => r.DateCreation)
            .ThenByDescending(r => r.Id)
            .Select(VersDto)
            .ToList();
    }

    // ------------------------------------------------------------------
    // Annulation et montant remboursable
    // ------------------------------------------------------------------

    /// <summary>Ce que donnerait l'annulation maintenant (sans rien annuler).</summary>
    public async Task<ApercuAnnulationDto> ApercuAnnulationAsync(int reservationId)
    {
        var reservation = await ObtenirReservationDuClientAsync(reservationId);

        if (reservation is null)
            return new ApercuAnnulationDto
            {
                ReservationId = reservationId,
                AnnulationPossible = false,
                Message = "Réservation introuvable."
            };

        return CalculerApercu(reservation);
    }

    /// <summary>
    /// Annule la réservation du client connecté. Une réservation payée est remboursée selon le délai
    /// avant le départ ; le module Réservation calcule le montant et transmet la demande au module D.
    /// </summary>
    public async Task<ResultatAnnulationDto> AnnulerAsync(int reservationId)
    {
        var reservation = await ObtenirReservationDuClientAsync(reservationId);

        if (reservation is null)
            return new ResultatAnnulationDto { Succes = false, Message = "Réservation introuvable." };

        var apercu = CalculerApercu(reservation);

        if (!apercu.AnnulationPossible)
            return new ResultatAnnulationDto { Succes = false, Message = apercu.Message };

        var maintenant = _horloge.Maintenant;
        bool etaitPayee = reservation.Statut == StatutReservation.Confirmee;

        reservation.Statut = StatutReservation.Annulee;
        reservation.DateAnnulation = maintenant;
        reservation.PourcentageRemboursement = apercu.PourcentageRemboursement;
        reservation.MontantRemboursableFcfa = apercu.MontantRemboursableFcfa;
        await _stockage.MettreAJourAsync(reservation);

        await _serviceSieges.LibererAsync(reservation.DepartId, reservation.ClientId, reservation.SiegeIds);

        // Le remboursement effectif est fait par le module D
        if (etaitPayee && apercu.MontantRemboursableFcfa > 0 && _remboursementService is not null)
        {
            await _remboursementService.DemanderRemboursementAsync(new DemandeRemboursementDto
            {
                ReservationId = reservation.Id,
                MontantRemboursableFcfa = apercu.MontantRemboursableFcfa,
                Motif = "Annulation par le client"
            });
        }

        await NotifierListeAttenteAsync(new[] { reservation.DepartId });

        return new ResultatAnnulationDto
        {
            Succes = true,
            Message = apercu.Message,
            PourcentageRemboursement = apercu.PourcentageRemboursement,
            MontantRemboursableFcfa = apercu.MontantRemboursableFcfa
        };
    }

    // ------------------------------------------------------------------
    // Modification
    // ------------------------------------------------------------------

    /// <summary>
    /// Change les sièges d'une réservation confirmée (jusqu'à 12 h avant le départ).
    /// Les nouveaux sièges sont donnés dans l'ordre des passagers qui ont un siège.
    /// Les nouveaux sièges doivent être libres ; les anciens sont libérés.
    /// </summary>
    public async Task<ResultatOperationDto> ModifierSiegesAsync(int reservationId, IReadOnlyList<int> nouveauxSiegeIds)
    {
        var reservation = await ObtenirReservationDuClientAsync(reservationId);

        if (reservation is null)
            return Echec("Réservation introuvable.");

        if (reservation.Statut != StatutReservation.Confirmee)
            return Echec("Seule une réservation confirmée peut être modifiée. Pour une réservation en attente de paiement, annulez-la puis recommencez.");

        var maintenant = _horloge.Maintenant;
        if ((reservation.DateHeureDepart - maintenant).TotalHours < HeuresMinModification)
            return Echec($"Les sièges ne peuvent plus être modifiés moins de {HeuresMinModification} heures avant le départ.");

        var passagersAvecSiege = reservation.Passagers.Where(p => p.SiegeId.HasValue).ToList();
        var nouveaux = (nouveauxSiegeIds ?? new List<int>()).ToList();

        if (nouveaux.Count != passagersAvecSiege.Count)
            return Echec($"Il faut choisir exactement {passagersAvecSiege.Count} siège(s).");

        if (nouveaux.Distinct().Count() != nouveaux.Count)
            return Echec("Un même siège ne peut pas être attribué à deux passagers.");

        var anciens = passagersAvecSiege.Select(p => p.SiegeId!.Value).ToHashSet();
        var aAjouter = nouveaux.Where(s => !anciens.Contains(s)).ToList();
        var aLiberer = anciens.Where(s => !nouveaux.Contains(s)).ToList();

        if (aAjouter.Count > 0)
        {
            var blocage = await _serviceSieges.BloquerAsync(reservation.DepartId, reservation.ClientId, aAjouter);

            if (!blocage.Succes)
                return Echec(string.Join(" ", blocage.Erreurs));

            bool confirme = await _serviceSieges.ConfirmerAsync(reservation.DepartId, reservation.ClientId, aAjouter);

            if (!confirme)
            {
                await _serviceSieges.LibererAsync(reservation.DepartId, reservation.ClientId, aAjouter);
                return Echec("Les nouveaux sièges n'ont pas pu être confirmés. Réessayez.");
            }
        }

        if (aLiberer.Count > 0)
            await _serviceSieges.LibererAsync(reservation.DepartId, reservation.ClientId, aLiberer);

        for (int i = 0; i < passagersAvecSiege.Count; i++)
            passagersAvecSiege[i].SiegeId = nouveaux[i];

        await _stockage.MettreAJourAsync(reservation);

        if (aLiberer.Count > 0)
            await NotifierListeAttenteAsync(new[] { reservation.DepartId });

        return new ResultatOperationDto { Succes = true, Message = "Les sièges ont été modifiés." };
    }

    // ------------------------------------------------------------------
    // Utilitaires
    // ------------------------------------------------------------------

    /// <summary>La réservation si elle existe et appartient au client connecté, après mise à jour des expirations.</summary>
    private async Task<Reservation?> ObtenirReservationDuClientAsync(int reservationId)
    {
        if (_contexte.ClientId is not int clientId)
            return null;

        await ExpirerReservationsAsync();

        var reservation = await _stockage.ObtenirAsync(reservationId);

        return reservation is not null && reservation.ClientId == clientId ? reservation : null;
    }

    private ApercuAnnulationDto CalculerApercu(Reservation reservation)
    {
        ApercuAnnulationDto apercu;

        switch (reservation.Statut)
        {
            case StatutReservation.EnAttente:
                apercu = new ApercuAnnulationDto
                {
                    AnnulationPossible = true,
                    Message = "Aucun paiement n'a été effectué : l'annulation est gratuite."
                };
                break;

            case StatutReservation.Confirmee:
                apercu = _calculateurRemboursement.Calculer(
                    reservation.DateHeureDepart, _horloge.Maintenant, reservation.MontantTotalFcfa);
                break;

            default:
                apercu = new ApercuAnnulationDto
                {
                    AnnulationPossible = false,
                    Message = $"La réservation est déjà « {reservation.Statut} »."
                };
                break;
        }

        apercu.ReservationId = reservation.Id;
        return apercu;
    }

    private async Task NotifierListeAttenteAsync(IEnumerable<int> departIds)
    {
        if (_listeAttente is null)
            return;

        foreach (int departId in departIds.Distinct())
            await _listeAttente.NotifierSiPlacesAsync(departId);
    }

    private static ResultatOperationDto Echec(string message) =>
        new() { Succes = false, Message = message };

    private static ReservationDto VersDto(Reservation r) => new()
    {
        Id = r.Id,
        Reference = r.Reference,
        DepartId = r.DepartId,
        Statut = r.Statut,
        DateCreation = r.DateCreation,
        ExpireLe = r.ExpireLe,
        NomLigne = r.NomLigne,
        VilleDepart = r.VilleDepart,
        VilleArrivee = r.VilleArrivee,
        DateHeureDepart = r.DateHeureDepart,
        TypeDeBus = r.TypeDeBus,
        CodePromo = r.CodePromo,
        TypeRemise = r.TypeRemise,
        PourcentageRemise = r.PourcentageRemise,
        MontantBilletsFcfa = r.MontantBilletsFcfa,
        MontantRemiseFcfa = r.MontantRemiseFcfa,
        MontantSupplementsFcfa = r.MontantSupplementsFcfa,
        MontantTotalFcfa = r.MontantTotalFcfa,
        DateAnnulation = r.DateAnnulation,
        PourcentageRemboursement = r.PourcentageRemboursement,
        MontantRemboursableFcfa = r.MontantRemboursableFcfa,
        Passagers = r.Passagers.Select(p => new PassagerReservationDto
        {
            Nom = p.Nom,
            Prenom = p.Prenom,
            Age = p.Age,
            Categorie = p.Categorie,
            SiegeId = p.SiegeId,
            BagageCabine = p.BagageCabine,
            BagageSoute = p.BagageSoute,
            PoidsSouteKg = p.PoidsSouteKg,
            TarifFcfa = p.TarifFcfa,
            KgSupplementaires = p.KgSupplementaires,
            SupplementBagagesFcfa = p.SupplementBagagesFcfa
        }).ToList()
    };
}
