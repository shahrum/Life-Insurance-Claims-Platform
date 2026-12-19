namespace MyClaims.Contracts.Events;

// sealed: Prevents inheritance
public sealed record PolicyEligibilityValidated(
    // identifies an individual event
    Guid EventId,
    // Associates related events within a workflow
    Guid CorrelationId,
    Guid ClaimId,
    Guid PolicyId,
    bool IsEligible,
    string Reason,
    DateTime OccurredAt,
    // Supports future contract evolution
    int Version = 1
);