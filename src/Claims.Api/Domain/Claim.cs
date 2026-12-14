namespace Claims.Api.Domain;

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
    // Domain to handle business logics
    public Claim(
        Guid customerId,
        Guid policyId,
        ClaimType type,
        string description)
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
            throw new InvalidOperationException(
                "Only draft claims can be submitted.");
        }

        Status = ClaimStatus.Submitted;
        SubmittedAt = DateTime.UtcNow;
    }
}