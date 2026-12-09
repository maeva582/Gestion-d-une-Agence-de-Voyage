using AgenceVoyage.Server.Reservations.Validations;
using AgenceVoyage.Shared.Reservations.Dtos;
using Xunit;

namespace AgenceVoyage.Tests.Reservations;

public class ValidateurPassagersTests
{
    private readonly ValidateurPassagers _validateur = new();

    private static PassagerDto Passager(int age, string nom = "MENDENG", string prenom = "Jean") =>
        new() { Nom = nom, Prenom = prenom, Age = age };

    [Fact]
    public void Un_adulte_seul_est_valide()
    {
        var resultat = _validateur.Valider(new[] { Passager(30) });

        Assert.True(resultat.EstValide);
    }

    [Fact]
    public void Un_adulte_avec_un_enfant_est_valide()
    {
        var resultat = _validateur.Valider(new[] { Passager(30), Passager(8) });

        Assert.True(resultat.EstValide);
    }

    [Fact]
    public void Un_enfant_seul_est_refuse()
    {
        var resultat = _validateur.Valider(new[] { Passager(8) });

        Assert.False(resultat.EstValide);
    }

    [Fact]
    public void Un_bebe_seul_est_refuse()
    {
        var resultat = _validateur.Valider(new[] { Passager(1) });

        Assert.False(resultat.EstValide);
    }

    [Fact]
    public void Deux_bebes_pour_un_seul_adulte_sont_refuses()
    {
        var resultat = _validateur.Valider(new[] { Passager(30), Passager(1), Passager(0) });

        Assert.False(resultat.EstValide);
    }

    [Fact]
    public void Deux_bebes_pour_deux_adultes_sont_valides()
    {
        var resultat = _validateur.Valider(new[] { Passager(30), Passager(35), Passager(1), Passager(0) });

        Assert.True(resultat.EstValide);
    }

    [Fact]
    public void Le_nom_et_le_prenom_sont_obligatoires()
    {
        var resultat = _validateur.Valider(new[] { Passager(30, nom: "", prenom: " ") });

        Assert.False(resultat.EstValide);
        Assert.Equal(2, resultat.Erreurs.Count);
    }

    [Fact]
    public void Un_age_invalide_est_refuse()
    {
        var resultat = _validateur.Valider(new[] { Passager(30), Passager(-5) });

        Assert.False(resultat.EstValide);
    }

    [Fact]
    public void Une_liste_vide_est_refusee()
    {
        var resultat = _validateur.Valider(new List<PassagerDto>());

        Assert.False(resultat.EstValide);
    }

    [Fact]
    public void Un_bebe_ne_necessite_pas_de_siege()
    {
        // Un adulte + un enfant + un bébé = 2 sièges
        int sieges = _validateur.NombreSiegesRequis(new[] { Passager(30), Passager(8), Passager(1) });

        Assert.Equal(2, sieges);
    }
}