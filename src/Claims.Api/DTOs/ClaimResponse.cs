using Claims.Api.Domain;

namespace Claims.Api.DTOs;

// I expose a dedicated response DTO rather than returning
// the domain entity directly. This decouples the public API
// contract from the internal domain and persistence models.
//
// Eligibility fields remain nullable to support the
// eventual consistency of our asynchronous workflow.

public record ClaimResponse(
    Guid Id,
    Guid CustomerId,
    Guid PolicyId,
    ClaimType Type,
    ClaimStatus Status,
    string Description,
    DateTime CreatedAt,
    DateTime? SubmittedAt,
    bool? IsPolicyEligible,
    string? PolicyEligibilityReason,
    DateTime? PolicyValidatedAt
);
