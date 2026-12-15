using Policy.Api.Domain;

namespace Policy.Api.DTOs;

public record ValidateEligibilityRequest(
    Guid PolicyId,
    Guid CustomerId,
    CoverageType Coverage,
    DateTime AssessmentDate
);