using DevSecOpsSaaS.Services;
using Xunit;

namespace DevSecOpsSaaS.Tests;

public class SessionOwnerServiceTests
{
    private readonly HorlogeDeTest _horloge = new();
    private readonly SessionOwnerService _sessions;

    public SessionOwnerServiceTests()
    {
        _sessions = new SessionOwnerService(_horloge);
    }

    [Fact]
    public void Chaque_connexion_recoit_un_jeton_different()
    {
        Assert.NotEqual(_sessions.Creer().Jeton, _sessions.Creer().Jeton);
    }

    [Fact]
    public void Une_session_expire_cote_serveur()
    {
        string jeton = _sessions.Creer().Jeton;
        Assert.True(_sessions.EstValide(jeton));

        _horloge.Avancer(SessionOwnerService.Duree);
        Assert.False(_sessions.EstValide(jeton));
    }

    [Fact]
    public void La_deconnexion_annule_seulement_cette_session()
    {
        string premiere = _sessions.Creer().Jeton;
        string seconde = _sessions.Creer().Jeton;
        _sessions.Revoquer(premiere);

        Assert.False(_sessions.EstValide(premiere));
        Assert.True(_sessions.EstValide(seconde));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("jeton-invente")]
    public void Un_jeton_inconnu_est_refuse(string? jeton)
    {
        Assert.False(_sessions.EstValide(jeton));
    }
}
