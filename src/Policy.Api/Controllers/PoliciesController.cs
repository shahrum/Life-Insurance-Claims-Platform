using Microsoft.AspNetCore.Mvc;
using Policy.Api.DTOs;
using Policy.Api.Services;

namespace Policy.Api.Controllers;

[ApiController]
[Route("api/policies")]
public class PoliciesController : ControllerBase
{
    private readonly IPolicyService _policyService;

    public PoliciesController(IPolicyService policyService)
    {
        _policyService = policyService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PolicyResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var policies = await _policyService.GetAllAsync(
            cancellationToken);

        return Ok(policies);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PolicyResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var policy = await _policyService.GetByIdAsync(
            id, cancellationToken);

        if (policy is null)
            return NotFound();

        return Ok(policy);
    }

    [HttpPost]
    public async Task<ActionResult<PolicyResponse>> Create(
        CreatePolicyRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var policy = await _policyService.CreateAsync(
                request, cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = policy.Id },
                policy);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("validate-eligibility")]
    public async Task<ActionResult<EligibilityResponse>> ValidateEligibility(
        ValidateEligibilityRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _policyService.ValidateEligibilityAsync(
            request, cancellationToken);

        return Ok(result);
    }
}
