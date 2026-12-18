namespace MyClaims.Contracts.Events;

// sealed: Prevents inheritance
public sealed record PolicyEligibilityValidated(
    Guid EventId,
    // Associates related events
    Guid CorrelationId,
    Guid ClaimId,
    Guid PolicyId,
    bool IsEligible,
    string Reason,
    DateTime OccurredAt,
    // Supports future contract evolution
    int Version = 1
);