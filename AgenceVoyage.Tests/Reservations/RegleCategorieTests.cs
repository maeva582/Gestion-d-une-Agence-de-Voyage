using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Reservations.Enums;
using AgenceVoyage.Shared.Reservations.Regles;
using Xunit;

namespace AgenceVoyage.Tests.Reservations;

public class RegleCategorieTests
{
    [Theory]
    [InlineData(0, CategoriePassager.Bebe)]
    [InlineData(1, CategoriePassager.Bebe)]
    [InlineData(2, CategoriePassager.Enfant)]
    [InlineData(11, CategoriePassager.Enfant)]
    [InlineData(12, CategoriePassager.Adulte)]
    [InlineData(30, CategoriePassager.Adulte)]
    public void La_categorie_depend_de_l_age(int age, CategoriePassager attendue)
    {
        Assert.Equal(attendue, RegleCategorie.DeterminerCategorie(age));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(121)]
    public void Un_age_invalide_est_refuse(int age)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RegleCategorie.DeterminerCategorie(age));
    }
}