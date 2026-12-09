using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Server.Reservations.Models;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Enums;

namespace AgenceVoyage.Server.Reservations.Services;

/// <summary>Historique des voyages effectués, avis et notes après le voyage.</summary>
public class ServiceAvis
{
    public const int NoteMin = 1;
    public const int NoteMax = 5;
    public const int LongueurMaxCommentaire = 500;

    private readonly ServiceReservations _reservations;
    private readonly IStockageAvis _stockage;
    private readonly IContexteUtilisateur _contexte;
    private readonly IHorloge _horloge;

    public ServiceAvis(ServiceReservations reservations, IStockageAvis stockage,
        IContexteUtilisateur contexte, IHorloge horloge)
    {
        _reservations = reservations;
        _stockage = stockage;
        _contexte = contexte;
        _horloge = horloge;
    }

    /// <summary>Dépose l'avis d'un voyage effectué. Un seul avis par réservation.</summary>
    public async Task<ResultatOperationDto> DeposerAsync(DeposerAvisDto demande)
    {
        ArgumentNullException.ThrowIfNull(demande);

        if (_contexte.ClientId is not int clientId)
            return Echec("Vous devez être connecté.");

        if (demande.Note < NoteMin || demande.Note > NoteMax)
            return Echec($"La note doit être comprise entre {NoteMin} et {NoteMax}.");

        string commentaire = (demande.Commentaire ?? string.Empty).Trim();
        if (commentaire.Length > LongueurMaxCommentaire)
            return Echec($"Le commentaire ne peut pas dépasser {LongueurMaxCommentaire} caractères.");

        var reservation = await _reservations.ObtenirAsync(demande.ReservationId);

        if (reservation is null)
            return Echec("Réservation introuvable.");

        if (reservation.Statut != StatutReservation.Confirmee)
            return Echec("Vous ne pouvez noter qu'un voyage que vous avez effectué.");

        var maintenant = _horloge.Maintenant;
        if (reservation.DateHeureDepart > maintenant)
            return Echec("Vous pourrez donner votre avis après le voyage.");

        if (await _stockage.ObtenirParReservationAsync(reservation.Id) is not null)
            return Echec("Vous avez déjà donné votre avis pour ce voyage.");

        await _stockage.AjouterAsync(new Avis
        {
            ReservationId = reservation.Id,
            ClientId = clientId,
            DepartId = reservation.DepartId,
            Note = demande.Note,
            Commentaire = commentaire,
            Date = maintenant,
            Trajet = $"{reservation.VilleDepart} → {reservation.VilleArrivee}"
        });

        return new ResultatOperationDto { Succes = true, Message = "Merci pour votre avis !" };
    }

    public async Task<IReadOnlyList<AvisDto>> ListerMesAvisAsync()
    {
        if (_contexte.ClientId is not int clientId)
            return new List<AvisDto>();

        var avis = await _stockage.ListerParClientAsync(clientId);

        return avis
            .OrderByDescending(a => a.Date)
            .ThenByDescending(a => a.Id)
            .Select(a => new AvisDto
            {
                Id = a.Id,
                ReservationId = a.ReservationId,
                Note = a.Note,
                Commentaire = a.Commentaire,
                Date = a.Date,
                Trajet = a.Trajet
            })
            .ToList();
    }

    /// <summary>Les voyages confirmés dont le départ est passé, du plus récent au plus ancien.</summary>
    public async Task<IReadOnlyList<HistoriqueVoyageDto>> ListerHistoriqueAsync()
    {
        var maintenant = _horloge.Maintenant;
        var reservations = await _reservations.ListerMesReservationsAsync();
        var avis = await ListerMesAvisAsync();

        return reservations
            .Where(r => r.Statut == StatutReservation.Confirmee && r.DateHeureDepart <= maintenant)
            .OrderByDescending(r => r.DateHeureDepart)
            .Select(r =>
            {
                var avisDuVoyage = avis.FirstOrDefault(a => a.ReservationId == r.Id);
                return new HistoriqueVoyageDto
                {
                    Reservation = r,
                    AvisDepose = avisDuVoyage is not null,
                    Note = avisDuVoyage?.Note
                };
            })
            .ToList();
    }

    private static ResultatOperationDto Echec(string message) =>
        new() { Succes = false, Message = message };
}
