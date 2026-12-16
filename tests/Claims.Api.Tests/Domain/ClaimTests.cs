using Claims.Api.Domain;
using Claims.Api.Domain.Exceptions;
using Xunit;

namespace Claims.Api.Tests.Domain;


// AAA pattern Arrange --> Act -- Assert
public class ClaimTests
{
    private static Claim CreateClaim()
    {
        return new Claim(
            Guid.NewGuid(),
            Guid.NewGuid(),
            ClaimType.IncomeProtection,
            "Unable to work due to an injury.");
    }

    [Fact]
    public void NewClaim_ShouldHaveDraftStatus()
    {
        // Arrange & Act
        var claim = CreateClaim();

        // Assert
        Assert.Equal(ClaimStatus.Draft, claim.Status);
        Assert.Null(claim.SubmittedAt);
    }

    [Fact]
    public void Submit_DraftClaim_ShouldChangeStatus()
    {
        // Arrange
        var claim = CreateClaim();

        // Act
        claim.Submit();

        // Assert
        Assert.Equal(
            ClaimStatus.Submitted, claim.Status);

        Assert.NotNull(claim.SubmittedAt);
    }

    [Fact]
    public void Submit_AlreadySubmittedClaim_ShouldThrow()
    {
        // Arrange
        var claim = CreateClaim();
        claim.Submit();

        // Act & Assert
        Assert.Throws<ClaimStateException>(
            () => claim.Submit());
    }

    [Fact]
    public void NewClaim_ShouldGenerateUniqueId()
    {
        // Arrange & Act
        var first = CreateClaim();
        var second = CreateClaim();

        // Assert
        Assert.NotEqual(Guid.Empty, first.Id);
        Assert.NotEqual(first.Id, second.Id);
    }
}
