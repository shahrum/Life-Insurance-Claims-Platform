namespace MyClaims.Contracts.Events;

// sealed: Prevents inheritance
public sealed record ClaimSubmitted(
    Guid EventId,
    Guid ClaimId,
    Guid CustomerId,
    Guid PolicyId,
    // I deliberately use string ClaimType instead of importing the Claims domain enum. 
    // This prevents our shared contracts library from depending on either microservice's internal domain model.
    string ClaimType,
    DateTime SubmittedAt,
    DateTime OccurredAt,
    // Supports future contract evolution
    int Version = 1
);