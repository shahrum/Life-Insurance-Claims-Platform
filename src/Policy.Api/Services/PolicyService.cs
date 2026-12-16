using Microsoft.EntityFrameworkCore;
using Policy.Api.DTOs;
using Policy.Api.Infrastructure;
using PolicyEntity = Policy.Api.Domain.Policy;

namespace Policy.Api.Services;

public class PolicyService : IPolicyService
{
    private readonly PolicyDbContext _dbContext;

    public PolicyService(PolicyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PolicyResponse> CreateAsync(
        CreatePolicyRequest request,
        CancellationToken cancellationToken)
    {
        var policy = new PolicyEntity(
            request.CustomerId,
            request.PolicyNumber,
            request.Coverage,
            request.SumInsured,
            request.StartDate,
            request.EndDate);

        _dbContext.Policies.Add(policy);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToResponse(policy);
    }

    public async Task<PolicyResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var policy = await _dbContext.Policies
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.Id == id,
                cancellationToken);

        return policy is null ? null : MapToResponse(policy);
    }

    public async Task<IEnumerable<PolicyResponse>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        var policies = await _dbContext.Policies
            .AsNoTracking()
            .OrderByDescending(p => p.StartDate)
            .ToListAsync(cancellationToken);

        return policies.Select(MapToResponse).ToList();
    }

    public async Task<EligibilityResponse> ValidateEligibilityAsync(
        ValidateEligibilityRequest request,
        CancellationToken cancellationToken)
    {
        var policy = await _dbContext.Policies
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.Id == request.PolicyId,
                cancellationToken);

        if (policy is null)
        {
            return new EligibilityResponse(
                request.PolicyId,
                false,
                "Policy not found.");
        }

        var isEligible = policy.IsEligible(
            request.CustomerId,
            request.Coverage,
            request.AssessmentDate);

        return new EligibilityResponse(
            policy.Id,
            isEligible,
            isEligible
                ? "Policy eligibility confirmed."
                : "Policy eligibility requirements not met.");
    }

    private static PolicyResponse MapToResponse(
        PolicyEntity policy)
    {
        return new PolicyResponse(
            policy.Id,
            policy.CustomerId,
            policy.PolicyNumber,
            policy.Coverage,
            policy.Status,
            policy.SumInsured,
            policy.StartDate,
            policy.EndDate);
    }
}
