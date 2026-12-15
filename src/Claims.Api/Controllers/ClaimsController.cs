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
    public async Task<ActionResult<IEnumerable<ClaimResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var claims = await _claimService.GetAllAsync(cancellationToken);

        return Ok(claims);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ClaimResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var claim = await _claimService.GetByIdAsync(
            id, cancellationToken);

        if (claim is null)
            return NotFound();

        return Ok(claim);
    }

    [HttpPost]
    public async Task<ActionResult<ClaimResponse>> Create(
        CreateClaimRequest request,
        CancellationToken cancellationToken)
    {
        var claim = await _claimService.CreateAsync(
            request, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = claim.Id },
            claim);
    }

    [HttpPost("{id:guid}/submit")]
    public async Task<ActionResult<ClaimResponse>> Submit(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var claim = await _claimService.SubmitAsync(
                id, cancellationToken);

            if (claim is null)
                return NotFound();

            return Ok(claim);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
