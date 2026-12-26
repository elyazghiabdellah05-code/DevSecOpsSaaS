using System.ComponentModel.DataAnnotations;
using DevSecOpsSaaS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevSecOpsSaaS.Controllers;

[ApiController]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[Route("api/owner/auth")]
public class OwnerAuthApiController : ControllerBase
{
    private readonly AccesOwnerService _accesOwner;
    private readonly SessionOwnerService _sessions;
    private readonly AuditService _auditService;

    public OwnerAuthApiController(
        AccesOwnerService accesOwner,
        SessionOwnerService sessions,
        AuditService auditService)
    {
        _accesOwner = accesOwner;
        _sessions = sessions;
        _auditService = auditService;
    }

    [HttpGet("status")]
    public IActionResult Status()
    {
        return Ok(new { authenticated = _accesOwner.SessionValide(Request) });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] OwnerLoginRequest request,
        CancellationToken cancellationToken)
    {
        if (_accesOwner.VerifierCle(request.MasterKey, HttpContext) is { } erreur)
        {
            // Un essai bloque n'est pas journalise : sinon l'attaquant remplirait le journal.
            if (erreur is UnauthorizedObjectResult)
            {
                await _auditService.EnregistrerAsync(
                    "AUTHENTIFICATION",
                    "OWNER_LOGIN_ECHOUE",
                    "Portail SaaS Owner (API)",
                    "Tentative d'authentification avec cle maitre invalide.",
                    null,
                    null,
                    "Inconnu",
                    cancellationToken: cancellationToken);
            }

            return erreur;
        }

        var (jeton, expiration) = _sessions.Creer();
        Response.Cookies.Append(SessionOwnerService.NomCookie, jeton, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Strict,
            Expires = expiration
        });

        await _auditService.EnregistrerAsync(
            "AUTHENTIFICATION",
            "OWNER_LOGIN_REUSSI",
            "Portail SaaS Owner (API)",
            "Connexion authentifiee via MasterKey.",
            null,
            null,
            "SaaS Owner",
            cancellationToken: cancellationToken);

        return Ok(new { authenticated = true });
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        _sessions.Revoquer(Request.Cookies[SessionOwnerService.NomCookie]);
        Response.Cookies.Delete(SessionOwnerService.NomCookie, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Strict
        });

        return Ok(new { authenticated = false });
    }

    public class OwnerLoginRequest
    {
        [Required(ErrorMessage = "La cle maitre est obligatoire.")]
        public string MasterKey { get; set; } = string.Empty;
    }
}
