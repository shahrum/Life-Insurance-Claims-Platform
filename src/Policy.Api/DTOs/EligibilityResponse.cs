namespace Policy.Api.DTOs;

public record EligibilityResponse(
    Guid PolicyId,
    bool IsEligible,
    string Reason
);