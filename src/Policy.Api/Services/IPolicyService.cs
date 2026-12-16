using Policy.Api.DTOs;

namespace Policy.Api.Services;

public interface IPolicyService
{
    Task<PolicyResponse> CreateAsync(
        CreatePolicyRequest request,
        CancellationToken cancellationToken);

    Task<PolicyResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<IEnumerable<PolicyResponse>> GetAllAsync(
        CancellationToken cancellationToken);

    Task<EligibilityResponse> ValidateEligibilityAsync(
        ValidateEligibilityRequest request,
        CancellationToken cancellationToken);
}
