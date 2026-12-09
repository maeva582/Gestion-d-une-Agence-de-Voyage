using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Paiements.Dtos;

namespace AgenceVoyage.Server.Paiements.Services;

/// <summary>
/// Validation d'un billet par le contrôleur à la montée dans le bus.
/// Le billet peut être scanné (QR code lu à la webcam) ou saisi à la main (numéro).
/// Un billet valide passe à « Embarque » : il ne peut plus être utilisé une deuxième fois.
/// </summary>
public class ValidateurBillet
{
    private readonly GenerateurBillet _generateur;
    private readonly TimeProvider _horloge;

    public ValidateurBillet(GenerateurBillet generateur, TimeProvider? horloge = null)
    {
        _generateur = generateur ?? throw new ArgumentNullException(nameof(generateur));
        _horloge = horloge ?? TimeProvider.System;
    }

    /// <summary>Validation à partir du QR code scanné.</summary>
    /// <param name="trouverBillet">Cherche le billet par son numéro (en base de données plus tard).</param>
    public ResultatValidationBilletDto ValiderQr(string? codeQr, Guid departControle, Func<string, BilletDto?> trouverBillet)
    {
        ArgumentNullException.ThrowIfNull(trouverBillet);

        if (!_generateur.LireCodeQr(codeQr, out string numero, out _))
            return Refus("Code QR invalide ou falsifié.");

        return Valider(trouverBillet(numero), departControle);
    }

    /// <summary>Validation à partir du numéro saisi à la main.</summary>
    public ResultatValidationBilletDto ValiderNumero(string? numero, Guid departControle, Func<string, BilletDto?> trouverBillet)
    {
        ArgumentNullException.ThrowIfNull(trouverBillet);

        if (string.IsNullOrWhiteSpace(numero))
            return Refus("Saisissez le numéro du billet.");

        return Valider(trouverBillet(numero.Trim().ToUpperInvariant()), departControle);
    }

    /// <summary>Règles de validation, communes au scan et à la saisie.</summary>
    public ResultatValidationBilletDto Valider(BilletDto? billet, Guid departControle)
    {
        if (billet is null)
            return Refus("Billet introuvable.");

        // Guid.Empty = le contrôleur n'a pas choisi de départ : on ne vérifie pas le départ.
        if (departControle != Guid.Empty && billet.DepartId != departControle)
            return Refus("Ce billet est pour un autre départ.", billet);

        switch (billet.Statut)
        {
            case StatutBillet.Embarque:
                return Refus($"Billet déjà utilisé (validé le {billet.ValideLe:dd/MM/yyyy à HH:mm}).", billet);
            case StatutBillet.Annule:
                return Refus("Billet annulé.", billet);
            case StatutBillet.Absent:
                return Refus("Passager marqué absent : voir le support.", billet);
        }

        billet.Statut = StatutBillet.Embarque;
        billet.ValideLe = _horloge.GetLocalNow().DateTime;

        string siege = billet.NumeroSiege is int n ? $"siège {n}" : "sans siège (bébé)";
        return new ResultatValidationBilletDto
        {
            Accepte = true,
            Message = $"Bon voyage, {billet.NomPassager} : {siege}.",
            Numero = billet.Numero,
            NomPassager = billet.NomPassager,
            NumeroSiege = billet.NumeroSiege
        };
    }

    private static ResultatValidationBilletDto Refus(string message, BilletDto? billet = null) => new()
    {
        Accepte = false,
        Message = message,
        Numero = billet?.Numero,
        NomPassager = billet?.NomPassager,
        NumeroSiege = billet?.NumeroSiege
    };
}
