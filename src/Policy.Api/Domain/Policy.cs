namespace Policy.Api.Domain;

public class Policy
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid CustomerId { get; private set; }

    public string PolicyNumber { get; private set; }

    public CoverageType Coverage { get; private set; }

    public PolicyStatus Status { get; private set; }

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
            throw new ArgumentException(
                "Sum insured must be greater than zero.");

        if (endDate <= startDate)
            throw new ArgumentException(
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
