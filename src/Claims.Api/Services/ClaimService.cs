using System.Collections.Concurrent;
using Claims.Api.Domain;
using Claims.Api.DTOs;

namespace Claims.Api.Services;

public class ClaimService : IClaimService
{
    private readonly ConcurrentDictionary<Guid, Claim> _claims = new();

    public ClaimResponse Create(CreateClaimRequest request)
    {
        var claim = new Claim(
            request.CustomerId,
            request.PolicyId,
            request.Type,
            request.Description
        );

        _claims[claim.Id] = claim;

        return MapToResponse(claim);
    }

    public ClaimResponse? GetById(Guid id)
    {
        return _claims.TryGetValue(id, out var claim)
            ? MapToResponse(claim)
            : null;
    }

    public IEnumerable<ClaimResponse> GetAll()
    {
        // .Select is TS .map
        return _claims.Values.Select(MapToResponse).ToList();
    }

    public ClaimResponse? Submit(Guid id)
    {
        if (!_claims.TryGetValue(id, out var claim))
        {
            return null;
        }

        lock (claim)
        {
            claim.Submit();

            return MapToResponse(claim);
        }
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
            claim.SubmittedAt
        );
    }
}