using Claims.Api.Domain;

namespace Claims.Api.DTOs;


// A record is a type designed primarily for representing data, with value-based equality.
// It is similar in purpose to a TypeScript data type:
public record ClaimResponse(
    Guid Id,
    Guid CustomerId,
    Guid PolicyId,
    ClaimType Type,
    ClaimStatus Status,
    string Description,
    DateTime CreatedAt,
    DateTime? SubmittedAt
);