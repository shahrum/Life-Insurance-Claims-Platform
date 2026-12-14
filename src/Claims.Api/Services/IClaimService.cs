using Claims.Api.DTOs;

namespace Claims.Api.Services;


// The interface defines what the service can do, without defining how it does it.
// This allows us to change the implementation without changing the controller.
public interface IClaimService
{
    ClaimResponse Create(CreateClaimRequest request);

    ClaimResponse? GetById(Guid id);

    IEnumerable<ClaimResponse> GetAll();

    ClaimResponse? Submit(Guid id);
}