using AgenceVoyage.Shared.Reservations.Contrats;
using AgenceVoyage.Server.Reservations.Models;
using AgenceVoyage.Shared.Reservations.Dtos;
using AgenceVoyage.Shared.Reservations.Regles;

namespace AgenceVoyage.Server.Reservations.Services;

/// <summary>Passagers fréquents : le client les enregistre une fois et les réutilise à chaque réservation.</summary>
public class ServicePassagersFrequents
{
    private readonly IStockagePassagersFrequents _stockage;
    private readonly IContexteUtilisateur _contexte;
    private readonly IHorloge _horloge;

    public ServicePassagersFrequents(IStockagePassagersFrequents stockage,
        IContexteUtilisateur contexte, IHorloge horloge)
    {
        _stockage = stockage;
        _contexte = contexte;
        _horloge = horloge;
    }

    public async Task<ResultatOperationDto> AjouterAsync(AjouterPassagerFrequentDto demande)
    {
        ArgumentNullException.ThrowIfNull(demande);

        if (_contexte.ClientId is not int clientId)
            return Echec("Vous devez être connecté.");

        string nom = (demande.Nom ?? string.Empty).Trim();
        string prenom = (demande.Prenom ?? string.Empty).Trim();

        if (nom.Length == 0 || prenom.Length == 0)
            return Echec("Le nom et le prénom sont obligatoires.");

        if (!RegleCategorie.EstAgeValide(demande.Age))
            return Echec($"L'âge doit être entre 0 et {RegleCategorie.AgeMaximum}.");

        var existants = await _stockage.ListerParClientAsync(clientId);

        if (existants.Any(p => string.Equals(p.Nom, nom, StringComparison.OrdinalIgnoreCase)
                            && string.Equals(p.Prenom, prenom, StringComparison.OrdinalIgnoreCase)))
            return Echec("Ce passager est déjà enregistré.");

        await _stockage.AjouterAsync(new PassagerFrequent
        {
            ClientId = clientId,
            Nom = nom,
            Prenom = prenom,
            AnneeNaissance = _horloge.Maintenant.Year - demande.Age
        });

        return new ResultatOperationDto { Succes = true, Message = "Passager enregistré." };
    }

    public async Task<IReadOnlyList<PassagerFrequentDto>> ListerAsync()
    {
        if (_contexte.ClientId is not int clientId)
            return new List<PassagerFrequentDto>();

        int anneeActuelle = _horloge.Maintenant.Year;
        var passagers = await _stockage.ListerParClientAsync(clientId);

        return passagers
            .OrderBy(p => p.Nom, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Prenom, StringComparer.OrdinalIgnoreCase)
            .Select(p => new PassagerFrequentDto
            {
                Id = p.Id,
                Nom = p.Nom,
                Prenom = p.Prenom,
                Age = anneeActuelle - p.AnneeNaissance
            })
            .ToList();
    }

    public async Task<ResultatOperationDto> SupprimerAsync(int id)
    {
        if (_contexte.ClientId is not int clientId)
            return Echec("Vous devez être connecté.");

        bool supprime = await _stockage.SupprimerAsync(clientId, id);

        return supprime
            ? new ResultatOperationDto { Succes = true, Message = "Passager supprimé." }
            : Echec("Passager introuvable.");
    }

    private static ResultatOperationDto Echec(string message) =>
        new() { Succes = false, Message = message };
}
