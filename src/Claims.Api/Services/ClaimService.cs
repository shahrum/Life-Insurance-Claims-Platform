using Claims.Api.Domain;
using Claims.Api.DTOs;
using Claims.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Services;

public class ClaimService : IClaimService
{
    private readonly ClaimsDbContext _dbContext;

    public ClaimService(ClaimsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ClaimResponse> CreateAsync(
        CreateClaimRequest request,
        CancellationToken cancellationToken)
    {
        var claim = new Claim(
            request.CustomerId,
            request.PolicyId,
            request.Type,
            request.Description);

        _dbContext.Claims.Add(claim);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToResponse(claim);
    }

    public async Task<ClaimResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var claim = await _dbContext.Claims
            .AsNoTracking()
            .FirstOrDefaultAsync(
                c => c.Id == id,
                cancellationToken);

        return claim is null ? null : MapToResponse(claim);
    }

    public async Task<IEnumerable<ClaimResponse>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        var claims = await _dbContext.Claims
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);

        return claims.Select(MapToResponse).ToList();
    }

    public async Task<ClaimResponse?> SubmitAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var claim = await _dbContext.Claims
            .FirstOrDefaultAsync(
                c => c.Id == id,
                cancellationToken);

        if (claim is null)
            return null;

        claim.Submit();

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToResponse(claim);
    }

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
            claim.SubmittedAt);
    }
}
