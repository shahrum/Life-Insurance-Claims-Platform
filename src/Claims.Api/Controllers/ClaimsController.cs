using Claims.Api.DTOs;
using Claims.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Claims.Api.Controllers;

[ApiController]
[Route("api/claims")]
public class ClaimsController : ControllerBase
{
    private readonly IClaimService _claimService;

    // not like angualr we can't do var service = new ClaimService(); instead we should declare our dependecy
    public ClaimsController(IClaimService claimService)
    {
        _claimService = claimService;
    }

    [HttpGet]
    public ActionResult<IEnumerable<ClaimResponse>> GetAll()
    {
        return Ok(_claimService.GetAll());
    }

    [HttpGet("{id:guid}")]
    public ActionResult<ClaimResponse> GetById(Guid id)
    {
        var claim = _claimService.GetById(id);

        if (claim is null)
        {
            return NotFound();
        }

        return Ok(claim);
    }

    [HttpPost]
    public ActionResult<ClaimResponse> Create(
        CreateClaimRequest request)
    {
        var claim = _claimService.Create(request);

        return CreatedAtAction(
            nameof(GetById),
            new { id = claim.Id },
            claim
        );
    }

    [HttpPost("{id:guid}/submit")]
    public ActionResult<ClaimResponse> Submit(Guid id)
    {
        try
        {
            var claim = _claimService.Submit(id);

            if (claim is null)
            {
                return NotFound();
            }

            return Ok(claim);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}