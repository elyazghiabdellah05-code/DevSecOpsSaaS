using System.Security.Claims;
using DevSecOpsSaaS.Data;
using DevSecOpsSaaS.Models;
using DevSecOpsSaaS.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DevSecOpsSaaS.Tests;

public class IsolationOrganisationTests
{
    private readonly string _nomBase = Guid.NewGuid().ToString();

    public IsolationOrganisationTests()
    {
        using var ctx = Ouvrir(null);
        ctx.Projets.AddRange(NouveauProjet("Projet A", 1), NouveauProjet("Projet B", 2));
        ctx.SaveChanges();
    }

    private static Projet NouveauProjet(string nom, int organisationId) => new()
    {
        Nom = nom,
        DepotUrl = "https://example.test/depot",
        CriticiteId = 1,
        OrganisationId = organisationId
    };

    private DevSecOpsContext Ouvrir(int? organisationId)
    {
        var http = new DefaultHttpContext();
        if (organisationId is { } id)
            http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("orgId", id.ToString())], "test"));

        var options = new DbContextOptionsBuilder<DevSecOpsContext>().UseInMemoryDatabase(_nomBase).Options;
        return new DevSecOpsContext(options, new ContexteOrganisation(new HttpContextAccessor { HttpContext = http }));
    }

    [Theory]
    [InlineData(1, "Projet A")]
    [InlineData(2, "Projet B")]
    public void Une_organisation_ne_voit_que_ses_projets(int organisationId, string attendu)
    {
        using var ctx = Ouvrir(organisationId);

        Assert.Equal(attendu, Assert.Single(ctx.Projets.ToList()).Nom);
    }

    [Fact]
    public void Sans_organisation_rien_n_est_visible()
    {
        using var ctx = Ouvrir(null);

        Assert.Empty(ctx.Projets.ToList());
    }

    [Fact]
    public void Ecrire_dans_une_autre_organisation_est_refuse()
    {
        using var ctx = Ouvrir(1);
        ctx.Projets.Add(NouveauProjet("Intrus", 2));

        Assert.Throws<UnauthorizedAccessException>(() => ctx.SaveChanges());
    }
}
