using DevSecOpsSaaS.Data;
using DevSecOpsSaaS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevSecOpsSaaS.Controllers.Api;

[ApiController]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[Route("api/owner/historique")]
public class OwnerHistoriqueApiController : ControllerBase
{
    private readonly DevSecOpsContext _dbContext;
    private readonly AccesOwnerService _accesOwner;

    public OwnerHistoriqueApiController(
        DevSecOpsContext dbContext,
        AccesOwnerService accesOwner)
    {
        _dbContext = dbContext;
        _accesOwner = accesOwner;
    }

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] string? categorie = null,
        [FromQuery] string? recherche = null,
        CancellationToken cancellationToken = default)
    {
        if (VerifierAccesOwner() is { } erreurAuth) return erreurAuth;

        var query = _dbContext.JournalAudits
            .IgnoreQueryFilters()
            .Include(j => j.Organisation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(categorie))
            query = query.Where(j => j.Categorie == categorie);

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            string terme = recherche.Trim().ToLower();
            query = query.Where(j =>
                j.ActeurNom.ToLower().Contains(terme) ||
                j.Cible.ToLower().Contains(terme) ||
                j.Action.ToLower().Contains(terme) ||
                (j.Details != null && j.Details.ToLower().Contains(terme)));
        }

        var entrees = await query
            .OrderByDescending(j => j.DateAction)
            .Take(200)
            .Select(j => new
            {
                journalAuditId = j.JournalAuditId,
                organisationId = j.OrganisationId,
                organisationNom = j.Organisation != null ? j.Organisation.Nom : "Plateforme",
                acteurNom = j.ActeurNom,
                categorie = j.Categorie,
                action = j.Action,
                cible = j.Cible,
                details = j.Details,
                dateAction = j.DateAction
            })
            .ToListAsync(cancellationToken);

        return Ok(new { evenements = entrees });
    }

    private IActionResult? VerifierAccesOwner() => _accesOwner.Verifier(HttpContext);
}