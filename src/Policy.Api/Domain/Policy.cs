using Policy.Api.Domain.Exceptions;

namespace Policy.Api.Domain;

// I used domain-driven design (DDD). I'm putting business behaviour inside the domain entity rather than scattering it across controllers.
public class Policy
{
    // Private setters prevent external code from modifying entity state arbitrarily.
    // Changes should occur through controlled domain methods that enforce business rules.
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid CustomerId { get; private set; }

    public string PolicyNumber { get; private set; }

    public CoverageType Coverage { get; private set; }

    public PolicyStatus Status { get; private set; }

    // float 6-9 digits good for Graphics
    // double 15-17digits good for Scientific calculation
    // decimal 28-29 it uses base-10 representation, 
    // avoiding many of the binary floating-point rounding issues associated with double digits good for financial calculations
    public decimal SumInsured { get; private set; }

    public DateTime StartDate { get; private set; }

    public DateTime EndDate { get; private set; }

    public Policy(
        Guid customerId,
        string policyNumber,
        CoverageType coverage,
        decimal sumInsured,
        DateTime startDate,
        DateTime endDate)
    {
        if (sumInsured <= 0)
            throw new PolicyValidationException(
                "Sum insured must be greater than zero.");

        if (endDate <= startDate)
            throw new PolicyValidationException(
                "End date must be after start date.");

        CustomerId = customerId;
        PolicyNumber = policyNumber;
        Coverage = coverage;
        SumInsured = sumInsured;
        StartDate = startDate;
        EndDate = endDate;
        Status = PolicyStatus.Active;
    }

    public bool IsEligible(
        Guid customerId,
        CoverageType coverage,
        DateTime assessmentDate)
    {
        return CustomerId == customerId
            && Status == PolicyStatus.Active
            && Coverage == coverage
            && assessmentDate >= StartDate
            && assessmentDate <= EndDate;
    }

    public void Cancel()
    {
        Status = PolicyStatus.Cancelled;
    }
}
