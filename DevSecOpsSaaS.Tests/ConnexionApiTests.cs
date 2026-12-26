using System.Net;
using System.Net.Http.Json;
using DevSecOpsSaaS.Data;
using DevSecOpsSaaS.Models;
using DevSecOpsSaaS.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace DevSecOpsSaaS.Tests;

/// <summary>Teste les vraies routes HTTP, avec une base en memoire a la place de SQL Server.</summary>
public class ConnexionApiTests : IDisposable
{
    private const string CleMaitre = "cle-maitre-de-test";
    private const string Email = "analyste@test.ma";
    private const string MotDePasse = "MotDePasse-de-test";

    private readonly WebApplicationFactory<Program> _application;
    private readonly HttpClient _client;

    public ConnexionApiTests()
    {
        string nomBase = Guid.NewGuid().ToString();
        _application = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Jwt:Key", "cle-de-test-uniquement-0123456789-abcdef");
            builder.UseSetting("SaasOwner:MasterKey", CleMaitre);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<DbContextOptions<DevSecOpsContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<DevSecOpsContext>>();
                services.AddDbContext<DevSecOpsContext>(options => options.UseInMemoryDatabase(nomBase));
            });
        });
        _client = _application.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false
        });

        using var scope = _application.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<DevSecOpsContext>();
        ctx.Utilisateurs.Add(new Utilisateur
        {
            Email = Email,
            MotDePasseHash = BCrypt.Net.BCrypt.HashPassword(MotDePasse, 4),
            Nom = "Test",
            Prenom = "Analyste",
            EstActif = true,
            Organisation = new Organisation { Nom = "Organisation de test" },
            Role = new RoleUtilisateur { Code = "AnalysteSOC", Libelle = "Analyste SOC" }
        });
        ctx.SaveChanges();
    }

    public void Dispose()
    {
        _client.Dispose();
        _application.Dispose();
    }

    private Task<HttpResponseMessage> Connecter(string motDePasse) =>
        _client.PostAsJsonAsync("/api/auth/login", new { email = Email, motDePasse });

    private Task<HttpResponseMessage> ConnecterOwner(string cle) =>
        _client.PostAsJsonAsync("/api/owner/auth/login", new { masterKey = cle });

    private Task<HttpResponseMessage> Envoyer(HttpMethod methode, string url, string enTete, string valeur)
    {
        var requete = new HttpRequestMessage(methode, url);
        requete.Headers.Add(enTete, valeur);
        return _client.SendAsync(requete);
    }

    [Fact]
    public async Task La_connexion_normale_fonctionne()
    {
        Assert.Equal(HttpStatusCode.OK, (await Connecter(MotDePasse)).StatusCode);
    }

    [Fact]
    public async Task Apres_cinq_echecs_meme_le_bon_mot_de_passe_est_bloque()
    {
        for (int i = 0; i < LimiteurConnexion.MaxParCompte; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await Connecter("mauvais")).StatusCode);

        HttpResponseMessage reponse = await Connecter(MotDePasse);

        Assert.Equal(HttpStatusCode.TooManyRequests, reponse.StatusCode);
        Assert.NotNull(reponse.Headers.RetryAfter);
    }

    [Fact]
    public async Task La_cle_maitre_est_bloquee_aussi_par_l_en_tete()
    {
        for (int i = 0; i < LimiteurConnexion.MaxParCompte; i++)
        {
            var refus = await Envoyer(HttpMethod.Get, "/api/organisations", "X-Owner-Key", $"mauvaise-{i}");
            Assert.Equal(HttpStatusCode.Unauthorized, refus.StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await ConnecterOwner(CleMaitre)).StatusCode);
    }

    [Fact]
    public async Task Un_cookie_owner_vole_ne_marche_plus_apres_la_deconnexion()
    {
        HttpResponseMessage connexion = await ConnecterOwner(CleMaitre);
        Assert.Equal(HttpStatusCode.OK, connexion.StatusCode);
        string cookie = connexion.Headers.GetValues("Set-Cookie")
            .Single(c => c.StartsWith(SessionOwnerService.NomCookie)).Split(';')[0];

        var avant = await Envoyer(HttpMethod.Get, "/api/owner/historique", "Cookie", cookie);
        Assert.Equal(HttpStatusCode.OK, avant.StatusCode);

        await Envoyer(HttpMethod.Post, "/api/owner/auth/logout", "Cookie", cookie);

        var apres = await Envoyer(HttpMethod.Get, "/api/owner/historique", "Cookie", cookie);
        Assert.Equal(HttpStatusCode.Unauthorized, apres.StatusCode);
    }
}
