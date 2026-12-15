using Policy.Api.Domain;

namespace Policy.Api.DTOs;

public record PolicyResponse(
    Guid Id,
    Guid CustomerId,
    string PolicyNumber,
    CoverageType Coverage,
    PolicyStatus Status,
    decimal SumInsured,
    DateTime StartDate,
    DateTime EndDate
);