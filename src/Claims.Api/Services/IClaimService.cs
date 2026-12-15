using Claims.Api.DTOs;

namespace Claims.Api.Services;

// In my Claims microservice, I initially implemented an in-memory repository. When introducing PostgreSQL and EF Core, 
// I converted the service methods to asynchronous operations and propagated cancellation tokens from the controller to the database layer.

public interface IClaimService
{
    // Promise<T>
    // Asynchronous programming allows the request thread to be released while waiting for I/O operations such as database queries or external API calls. 
    // This improves scalability and allows the application to handle more concurrent requests.
    Task<ClaimResponse> CreateAsync(
        CreateClaimRequest request,
        CancellationToken cancellationToken);

    Task<ClaimResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<IEnumerable<ClaimResponse>> GetAllAsync(
        // AbortSignal
        // enables cooperative cancellation of operations, such as cancelling a database query when the client disconnects, provided cancellation is propagated to the underlying operation.
        CancellationToken cancellationToken);

    Task<ClaimResponse?> SubmitAsync(
        Guid id,
        CancellationToken cancellationToken);
}
