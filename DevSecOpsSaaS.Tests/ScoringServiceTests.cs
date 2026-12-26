using DevSecOpsSaaS.Models;
using DevSecOpsSaaS.Models.Enums;
using DevSecOpsSaaS.Services;
using Xunit;

namespace DevSecOpsSaaS.Tests;

public class ScoringServiceTests
{
    private static readonly ParametreScoring Parametres = new()
    {
        FacteurFaible = 1.00m,
        FacteurMoyenne = 1.50m,
        FacteurHaute = 2.00m,
        FacteurCritique = 2.50m,
        FacteurInternet = 1.50m,
        FacteurInterne = 1.00m,
        SeuilAlerte = 8.00m
    };

    // CalculerScore n'utilise pas la base de donnees.
    private readonly ScoringService _scoring = new(null!);

    [Theory]
    [InlineData(9.4, GraviteCode.Critique, true, 35.25)]
    [InlineData(7.5, GraviteCode.Haute, false, 15.00)]
    [InlineData(5.5, GraviteCode.Moyenne, true, 12.38)]
    [InlineData(3.0, GraviteCode.Faible, false, 3.00)]
    public void Calcule_le_score_reel(double scoreBrut, GraviteCode gravite, bool internet, double attendu)
    {
        var resultat = _scoring.CalculerScore((decimal)scoreBrut, gravite, internet, Parametres);

        Assert.Equal((decimal)attendu, resultat.ScoreReel);
    }

    [Theory]
    [InlineData(4.0, true)]
    [InlineData(3.99, false)]
    public void L_alerte_part_des_que_le_seuil_est_atteint(double scoreBrut, bool alerte)
    {
        var resultat = _scoring.CalculerScore((decimal)scoreBrut, GraviteCode.Haute, false, Parametres);

        Assert.Equal(alerte, resultat.DepasseSeuil);
    }
}
