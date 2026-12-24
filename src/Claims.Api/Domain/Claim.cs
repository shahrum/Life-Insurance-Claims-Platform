namespace Claims.Api.Domain;

using Claims.Api.Domain.Exceptions;

public class Claim
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid CustomerId { get; private set; }

    public Guid PolicyId { get; private set; }

    public ClaimType Type { get; private set; }

    public ClaimStatus Status { get; private set; }

    public string Description { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? SubmittedAt { get; private set; }
    public bool? IsPolicyEligible { get; private set; }

    public string? PolicyEligibilityReason { get; private set; }

    public DateTime? PolicyValidatedAt { get; private set; }

    // Domain to handle business logics
    public Claim(Guid customerId, Guid policyId, ClaimType type, string description)
    {
        CustomerId = customerId;
        PolicyId = policyId;
        Type = type;
        Description = description;
        Status = ClaimStatus.Draft;
        CreatedAt = DateTime.UtcNow;
    }

    public void Submit()
    {
        if (Status != ClaimStatus.Draft)
        {
            throw new ClaimStateException("Only draft claims can be submitted.");
        }

        Status = ClaimStatus.Submitted;
        SubmittedAt = DateTime.UtcNow;
    }

    // I keep claim state transitions within the domain entity
    // rather than allowing external consumers to modify the
    // status directly.
    //
    // This ensures that business invariants are enforced
    // consistently regardless of whether the operation is
    // triggered by an HTTP request or an integration event.
    //
    // Policy eligibility is a prerequisite for claim assessment,
    // not an approval of the claim itself.
    public void ApplyPolicyEligibility(bool isEligible, string reason, DateTime validatedAt)
    {
        if (Status != ClaimStatus.Submitted)
        {
            throw new ClaimStateException(
                "Policy eligibility can only be applied to submitted claims."
            );
        }

        IsPolicyEligible = isEligible;
        PolicyEligibilityReason = reason;
        PolicyValidatedAt = validatedAt;

        Status = isEligible ? ClaimStatus.UnderAssessment : ClaimStatus.Declined;
    }
}
