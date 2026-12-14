// Data Transfer Object: It defines the data entering and leaving our API without exposing our internal domain model directly.

using System.ComponentModel.DataAnnotations;
using Claims.Api.Domain;

namespace Claims.Api.DTOs;


public record CreateClaimRequest(
    Guid CustomerId,
    Guid PolicyId,
    ClaimType Type,
    [Required]
    [StringLength(1000, MinimumLength = 5)]
    string Description
);