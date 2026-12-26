using DevSecOpsSaaS.Services;
using Xunit;

namespace DevSecOpsSaaS.Tests;

public class LimiteurConnexionTests
{
    private readonly HorlogeDeTest _horloge = new();
    private readonly LimiteurConnexion _limiteur;

    public LimiteurConnexionTests()
    {
        _limiteur = new LimiteurConnexion(_horloge);
    }

    private void Echouer(string compte, string adresse, int fois)
    {
        for (int i = 0; i < fois; i++)
            Assert.True(_limiteur.TenterEssai(compte, adresse, out _));
    }

    [Fact]
    public void Bloque_apres_cinq_essais_sur_le_meme_compte()
    {
        Echouer("a@test.ma", "10.0.0.1", LimiteurConnexion.MaxParCompte);

        Assert.False(_limiteur.TenterEssai("a@test.ma", "10.0.0.1", out TimeSpan attente));
        Assert.Equal(LimiteurConnexion.Fenetre, attente);
    }

    [Fact]
    public void Debloque_a_la_fin_de_la_fenetre()
    {
        Echouer("a@test.ma", "10.0.0.1", LimiteurConnexion.MaxParCompte);
        _horloge.Avancer(LimiteurConnexion.Fenetre);

        Assert.True(_limiteur.TenterEssai("a@test.ma", "10.0.0.1", out _));
    }

    [Fact]
    public void Un_attaquant_ne_bloque_pas_le_vrai_utilisateur_depuis_une_autre_adresse()
    {
        Echouer("a@test.ma", "10.0.0.66", LimiteurConnexion.MaxParCompte);

        Assert.True(_limiteur.TenterEssai("a@test.ma", "10.0.0.1", out _));
    }

    [Fact]
    public void Bloque_une_adresse_qui_essaie_beaucoup_de_comptes()
    {
        for (int i = 0; i < LimiteurConnexion.MaxParAdresse; i++)
            Assert.True(_limiteur.TenterEssai($"compte{i}@test.ma", "10.0.0.66", out _));

        Assert.False(_limiteur.TenterEssai("encore-un@test.ma", "10.0.0.66", out _));
    }

    [Fact]
    public void Une_reussite_remet_le_compte_a_zero()
    {
        Echouer("a@test.ma", "10.0.0.1", LimiteurConnexion.MaxParCompte);
        _limiteur.SignalerReussite("a@test.ma", "10.0.0.1");

        Echouer("a@test.ma", "10.0.0.1", LimiteurConnexion.MaxParCompte);
    }
}
