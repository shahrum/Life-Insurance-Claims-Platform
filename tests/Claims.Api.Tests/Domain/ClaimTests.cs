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
            "Unable to work due to an injury."
        );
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
        Assert.Equal(ClaimStatus.Submitted, claim.Status);

        Assert.NotNull(claim.SubmittedAt);
    }

    [Fact]
    public void Submit_AlreadySubmittedClaim_ShouldThrow()
    {
        // Arrange
        var claim = CreateClaim();
        claim.Submit();

        // Act & Assert
        Assert.Throws<ClaimStateException>(() => claim.Submit());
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

    [Fact]
    public void NewClaim_ShouldHavePendingPolicyEligibility()
    {
        // Arrange & Act
        var claim = CreateClaim();

        // Assert
        Assert.Null(claim.IsPolicyEligible);
        Assert.Null(claim.PolicyEligibilityReason);
        Assert.Null(claim.PolicyValidatedAt);
    }

    // I use parameterised tests to verify both eligibility
    // outcomes without duplicating the same test logic.
    //
    // These tests focus on domain behaviour independently
    // of the database, HTTP layer and messaging infrastructure.

    [Theory]
    [InlineData(true, ClaimStatus.UnderAssessment)]
    [InlineData(false, ClaimStatus.Declined)]
    public void ApplyPolicyEligibility_SubmittedClaim_ShouldUpdateStatus(
        bool isEligible,
        ClaimStatus expectedStatus
    )
    {
        // Arrange
        var claim = CreateClaim();
        claim.Submit();

        var validatedAt = DateTime.UtcNow;
        var reason = "Policy eligibility evaluated.";

        // Act
        claim.ApplyPolicyEligibility(isEligible, reason, validatedAt);

        // Assert
        Assert.Equal(expectedStatus, claim.Status);
        Assert.Equal(isEligible, claim.IsPolicyEligible);
        Assert.Equal(reason, claim.PolicyEligibilityReason);
        Assert.Equal(validatedAt, claim.PolicyValidatedAt);
    }

    // I test invalid state transitions to ensure domain
    // invariants cannot be bypassed by external callers,
    // including asynchronous message consumers.

    [Fact]
    public void ApplyPolicyEligibility_DraftClaim_ShouldThrow()
    {
        // Arrange
        var claim = CreateClaim();

        // Act & Assert
        Assert.Throws<ClaimStateException>(() =>
            claim.ApplyPolicyEligibility(true, "Policy eligibility confirmed.", DateTime.UtcNow)
        );

        Assert.Equal(ClaimStatus.Draft, claim.Status);
        Assert.Null(claim.IsPolicyEligible);
    }

    // I protect the domain from accidental repeated state
    // transitions.
    //
    // This guard alone does not provide idempotent message
    // processing. The consumer must recognise duplicate
    // deliveries and acknowledge them appropriately.
    //
    // TODO: Introduce explicit idempotency handling at the
    // application and messaging layers.

    [Fact]
    public void ApplyPolicyEligibility_AlreadyValidatedClaim_ShouldThrow()
    {
        // Arrange
        var claim = CreateClaim();
        claim.Submit();

        claim.ApplyPolicyEligibility(true, "Policy eligibility confirmed.", DateTime.UtcNow);

        // Act & Assert
        Assert.Throws<ClaimStateException>(() =>
            claim.ApplyPolicyEligibility(false, "Conflicting eligibility result.", DateTime.UtcNow)
        );

        Assert.Equal(ClaimStatus.UnderAssessment, claim.Status);
        Assert.True(claim.IsPolicyEligible);
    }
}
