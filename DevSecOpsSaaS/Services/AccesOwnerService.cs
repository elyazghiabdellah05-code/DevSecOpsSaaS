using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace DevSecOpsSaaS.Services;

/// <summary>Verifie l'acces du proprietaire : session ouverte sur /owner/login ou en-tete X-Owner-Key.</summary>
public class AccesOwnerService
{
    private const string EnTeteCle = "X-Owner-Key";
    private const string CompteLimiteur = "owner";

    private readonly IConfiguration _configuration;
    private readonly SessionOwnerService _sessions;
    private readonly LimiteurConnexion _limiteur;

    public AccesOwnerService(
        IConfiguration configuration,
        SessionOwnerService sessions,
        LimiteurConnexion limiteur)
    {
        _configuration = configuration;
        _sessions = sessions;
        _limiteur = limiteur;
    }

    public bool SessionValide(HttpRequest requete) =>
        !string.IsNullOrWhiteSpace(CleMaitre)
        && _sessions.EstValide(requete.Cookies[SessionOwnerService.NomCookie]);

    /// <summary>Renvoie null si l'acces est autorise, sinon la reponse d'erreur a renvoyer.</summary>
    public IActionResult? Verifier(HttpContext contexte)
    {
        if (string.IsNullOrWhiteSpace(CleMaitre))
            return NonConfigure();

        if (SessionValide(contexte.Request))
            return null;

        string? cleFournie = contexte.Request.Headers[EnTeteCle].FirstOrDefault()?.Trim();
        if (!string.IsNullOrEmpty(cleFournie))
            return VerifierCle(cleFournie, contexte);

        return new UnauthorizedObjectResult(new
        {
            message = "Authentification SaaS Owner requise : fournissez l'en-tete X-Owner-Key ou connectez-vous sur /owner/login."
        });
    }

    /// <summary>Compare la cle maitre en comptant l'essai. Renvoie null si la cle est bonne.</summary>
    public IActionResult? VerifierCle(string cle, HttpContext contexte)
    {
        string? cleMaitre = CleMaitre;
        if (string.IsNullOrWhiteSpace(cleMaitre))
            return NonConfigure();

        string adresse = AdresseClient(contexte);
        if (!_limiteur.TenterEssai(CompteLimiteur, adresse, out TimeSpan attente))
            return TropDEssais(contexte.Response, attente);

        if (!ComparerTempsConstant(cle.Trim(), cleMaitre))
            return new UnauthorizedObjectResult(new { message = "Cle maitre proprietaire invalide." });

        _limiteur.SignalerReussite(CompteLimiteur, adresse);
        return null;
    }

    public static string AdresseClient(HttpContext contexte) =>
        contexte.Connection.RemoteIpAddress?.ToString() ?? "inconnue";

    public static IActionResult TropDEssais(HttpResponse reponse, TimeSpan attente)
    {
        int secondes = Math.Max(1, (int)Math.Ceiling(attente.TotalSeconds));
        int minutes = (int)Math.Ceiling(secondes / 60.0);
        reponse.Headers.RetryAfter = secondes.ToString(CultureInfo.InvariantCulture);

        return new ObjectResult(new { message = $"Trop d'essais. Reessayez dans {minutes} min." })
        {
            StatusCode = StatusCodes.Status429TooManyRequests
        };
    }

    private string? CleMaitre => _configuration["SaasOwner:MasterKey"];

    private static IActionResult NonConfigure() =>
        new ObjectResult(new { message = "SaasOwner:MasterKey n'est pas configure dans user-secrets." })
        {
            StatusCode = StatusCodes.Status503ServiceUnavailable
        };

    private static bool ComparerTempsConstant(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(a)),
            SHA256.HashData(Encoding.UTF8.GetBytes(b)));
}
