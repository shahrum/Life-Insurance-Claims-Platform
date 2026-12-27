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
        var wasUpdated = claim.ApplyPolicyEligibility(isEligible, reason, validatedAt);

        // Assert
        Assert.True(wasUpdated);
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

    // I distinguish duplicate eligibility results from
    // conflicting business decisions.
    //
    // Identical results are safe to ignore, but conflicting
    // results must not silently overwrite an existing decision.

    [Fact]
    public void ApplyPolicyEligibility_ConflictingResult_ShouldThrow()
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

    // I verify that repeated eligibility operations do not
    // modify the original business decision or its timestamp.
    //
    // This protects against sequential duplicate deliveries
    // under Service Bus at-least-once delivery semantics.

    [Theory]
    [InlineData(true, ClaimStatus.UnderAssessment)]
    [InlineData(false, ClaimStatus.Declined)]
    public void ApplyPolicyEligibility_DuplicateResult_ShouldNotUpdateClaim(
        bool isEligible,
        ClaimStatus expectedStatus
    )
    {
        // Arrange
        var claim = CreateClaim();
        claim.Submit();

        var originalValidatedAt = DateTime.UtcNow;
        var duplicateValidatedAt = originalValidatedAt.AddMinutes(5);
        var reason = "Policy eligibility evaluated.";

        var firstResult = claim.ApplyPolicyEligibility(isEligible, reason, originalValidatedAt);

        // Act
        var duplicateResult = claim.ApplyPolicyEligibility(
            isEligible,
            reason,
            duplicateValidatedAt
        );

        // Assert
        Assert.True(firstResult);
        Assert.False(duplicateResult);

        Assert.Equal(expectedStatus, claim.Status);
        Assert.Equal(isEligible, claim.IsPolicyEligible);
        Assert.Equal(reason, claim.PolicyEligibilityReason);
        Assert.Equal(originalValidatedAt, claim.PolicyValidatedAt);
    }

    [Fact]
    public void ApplyPolicyEligibility_ConflictingReason_ShouldThrow()
    {
        // Arrange
        var claim = CreateClaim();
        claim.Submit();

        var validatedAt = DateTime.UtcNow;
        var originalReason = "Policy eligibility confirmed.";

        claim.ApplyPolicyEligibility(true, originalReason, validatedAt);

        // Act & Assert
        Assert.Throws<ClaimStateException>(() =>
            claim.ApplyPolicyEligibility(
                true,
                "Different eligibility reason.",
                validatedAt.AddMinutes(5)
            )
        );

        Assert.Equal(ClaimStatus.UnderAssessment, claim.Status);
        Assert.True(claim.IsPolicyEligible);
        Assert.Equal(originalReason, claim.PolicyEligibilityReason);
        Assert.Equal(validatedAt, claim.PolicyValidatedAt);
    }
}
