namespace Claims.Api.Domain;

public enum ClaimStatus
{
    Draft,
    Submitted,
    AwaitingDocuments,
    UnderAssessment,
    Approved,
    Declined,
    Closed
}