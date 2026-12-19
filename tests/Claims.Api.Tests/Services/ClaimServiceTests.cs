
using Claims.Api.Domain;
using Claims.Api.Infrastructure;
using Claims.Api.Services;
using Claims.Api.Tests.Fakes;
using Microsoft.EntityFrameworkCore;
using MyClaims.Contracts.Events;
using Xunit;
using Claims.Api.DTOs; 

namespace Claims.Api.Tests.Services;

public class ClaimServiceTests
{
    private static ClaimsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ClaimsDbContext>()
        // Each test gets its own isolated database, preventing data from one test interfering with another.
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ClaimsDbContext(options);
    }

    [Fact]
    public async Task SubmitAsync_ShouldPublishClaimSubmittedEvent()
    {
        // Arrange
        await using var dbContext = CreateDbContext();

        var eventPublisher = new FakeEventPublisher();

        var service = new ClaimService(
            dbContext,
            eventPublisher);

        var claim = new Claim(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Enum.GetValues<ClaimType>()[0],
            "Test insurance claim");

        dbContext.Claims.Add(claim);

        await dbContext.SaveChangesAsync();

        // Act
        var result = await service.SubmitAsync(
            claim.Id,
            CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(ClaimStatus.Submitted, result.Status);

        var published = Assert.Single(
            eventPublisher.PublishedEvents);

        Assert.Equal("claim-submitted", published.Topic);

        var integrationEvent =
            Assert.IsType<ClaimSubmitted>(published.Event);

        Assert.Equal(claim.Id, integrationEvent.ClaimId);
        Assert.Equal(claim.CustomerId, integrationEvent.CustomerId);
        Assert.Equal(claim.PolicyId, integrationEvent.PolicyId);
        Assert.NotEqual(Guid.Empty, integrationEvent.EventId);
    }


    [Fact]
    public async Task SubmitAsync_ShouldNotPublishEvent_WhenClaimDoesNotExist()
    {
        // Arrange
        await using var dbContext = CreateDbContext();

        var eventPublisher = new FakeEventPublisher();

        var service = new ClaimService(
            dbContext,
            eventPublisher);

        // Act
        var result = await service.SubmitAsync(
            Guid.NewGuid(),
            CancellationToken.None);

        // Assert
        Assert.Null(result);

        Assert.Empty(eventPublisher.PublishedEvents);
    }

    [Fact]
    public async Task CreateAsync_ShouldNotPublishEvent()
    {
        // Arrange
        await using var dbContext = CreateDbContext();

        var eventPublisher = new FakeEventPublisher();

        var service = new ClaimService(
            dbContext,
            eventPublisher);

        var request = new CreateClaimRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Enum.GetValues<ClaimType>()[0],
            "Test draft claim");

        // Act
        var result = await service.CreateAsync(
            request,
            CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(ClaimStatus.Draft, result.Status);

        Assert.Empty(eventPublisher.PublishedEvents);

        Assert.Equal(1, await dbContext.Claims.CountAsync());
    }
}
