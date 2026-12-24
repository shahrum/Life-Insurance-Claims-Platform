using Claims.Api.Domain;
using Claims.Api.DTOs;
using Claims.Api.Infrastructure;
using Claims.Api.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using MyClaims.Contracts.Events;

namespace Claims.Api.Services;

public class ClaimService : IClaimService
{
    private readonly ClaimsDbContext _dbContext;
    private readonly IEventPublisher _eventPublisher;

    public ClaimService(ClaimsDbContext dbContext, IEventPublisher eventPublisher)
    {
        _dbContext = dbContext;
        _eventPublisher = eventPublisher;
    }

    public async Task<ClaimResponse> CreateAsync(
        CreateClaimRequest request,
        CancellationToken cancellationToken
    )
    {
        var claim = new Claim(
            request.CustomerId,
            request.PolicyId,
            request.Type,
            request.Description
        );

        _dbContext.Claims.Add(claim);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToResponse(claim);
    }

    public async Task<ClaimResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var claim = await _dbContext
            .Claims.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        return claim is null ? null : MapToResponse(claim);
    }

    public async Task<IEnumerable<ClaimResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var claims = await _dbContext
            .Claims.AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);

        return claims.Select(MapToResponse).ToList();
    }

    public async Task<ClaimResponse?> SubmitAsync(Guid id, CancellationToken cancellationToken)
    {
        var claim = await _dbContext.Claims.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (claim is null)
            return null;

        claim.Submit();

        await _dbContext.SaveChangesAsync(cancellationToken);

        // Create integration event
        var claimSubmitted = new ClaimSubmitted(
            EventId: Guid.NewGuid(),
            ClaimId: claim.Id,
            CustomerId: claim.CustomerId,
            PolicyId: claim.PolicyId,
            ClaimType: claim.Type.ToString(),
            SubmittedAt: claim.SubmittedAt
                ?? throw new InvalidOperationException(
                    "Submitted claim must have a submission timestamp."
                ),
            // Distributed applications may operate across multiple regions and time zones.
            // Using UTC ensures consistent timestamps across services, databases, logs and messages.
            OccurredAt: DateTime.UtcNow
        );

        // Publish integration event to Azure Service Bus
        await _eventPublisher.PublishAsync("claim-submitted", claimSubmitted, cancellationToken);

        return MapToResponse(claim);
    }

    // I centralise domain-to-DTO mapping to ensure consistent
    // API responses across create, retrieve and submit operations.
    //
    // Manual mapping keeps the transformation explicit and avoids
    // introducing an unnecessary mapping library for a small domain.
    private static ClaimResponse MapToResponse(Claim claim)
    {
        return new ClaimResponse(
            claim.Id,
            claim.CustomerId,
            claim.PolicyId,
            claim.Type,
            claim.Status,
            claim.Description,
            claim.CreatedAt,
            claim.SubmittedAt,
            claim.IsPolicyEligible,
            claim.PolicyEligibilityReason,
            claim.PolicyValidatedAt
        );
    }
}
