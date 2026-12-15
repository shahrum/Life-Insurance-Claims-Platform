using System.ComponentModel.DataAnnotations;
using Policy.Api.Domain;

namespace Policy.Api.DTOs;

public record CreatePolicyRequest(
    Guid CustomerId,

    [Required]
    [StringLength(50, MinimumLength = 3)]
    string PolicyNumber,

    CoverageType Coverage,

    decimal SumInsured,

    DateTime StartDate,

    DateTime EndDate
);