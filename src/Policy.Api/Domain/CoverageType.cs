namespace Policy.Api.Domain;

// I intentionally not importing ClaimType from Claims.Api.
// Each microservice should own its internal domain model. 
// Sharing internal domain entities would introduce unnecessary coupling between the services.
public enum CoverageType
{
    IncomeProtection,
    TotalPermanentDisability,
    Trauma
}