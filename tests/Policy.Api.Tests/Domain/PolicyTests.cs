using Policy.Api.Domain;
using Policy.Api.Domain.Exceptions;
using PolicyEntity = Policy.Api.Domain.Policy;
using Xunit;

namespace Policy.Api.Tests.Domain;

public class PolicyTests
{
    private static readonly Guid CustomerId =
        Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly DateTime StartDate =
        new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime EndDate =
        new(2030, 12, 31, 0, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime AssessmentDate =
        new(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static PolicyEntity CreatePolicy(
        decimal sumInsured = 500000m)
    {
        return new PolicyEntity(
            CustomerId,
            "POL-TEST-001",
            CoverageType.IncomeProtection,
            sumInsured,
            StartDate,
            EndDate);
    }

    [Fact]
    public void NewPolicy_ShouldBeActive()
    {
        var policy = CreatePolicy();

        Assert.Equal(PolicyStatus.Active, policy.Status);
    }

    [Fact]
    public void IsEligible_ValidPolicy_ShouldReturnTrue()
    {
        var policy = CreatePolicy();

        var result = policy.IsEligible(
            CustomerId,
            CoverageType.IncomeProtection,
            AssessmentDate);

        Assert.True(result);
    }

    [Fact]
    public void IsEligible_WrongCustomer_ShouldReturnFalse()
    {
        var policy = CreatePolicy();

        var result = policy.IsEligible(
            Guid.NewGuid(),
            CoverageType.IncomeProtection,
            AssessmentDate);

        Assert.False(result);
    }

    [Fact]
    public void IsEligible_WrongCoverage_ShouldReturnFalse()
    {
        var policy = CreatePolicy();

        var result = policy.IsEligible(
            CustomerId,
            CoverageType.Trauma,
            AssessmentDate);

        Assert.False(result);
    }

    [Fact] // A single test scenario eq JS test()
    public void IsEligible_CancelledPolicy_ShouldReturnFalse()
    {
        var policy = CreatePolicy();
        policy.Cancel();

        var result = policy.IsEligible(
            CustomerId,
            CoverageType.IncomeProtection,
            AssessmentDate);

        Assert.False(result);
    }

    [Theory] // Parameterised test eq TS : test.each()
    [InlineData(2025)] // Supplies test parameters eq TS: Array of test cases
    [InlineData(2031)]
    public void IsEligible_OutsideCoveragePeriod_ShouldReturnFalse(
        int year)
    {
        var policy = CreatePolicy();

        var assessmentDate = new DateTime(
            year, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        var result = policy.IsEligible(
            CustomerId,
            CoverageType.IncomeProtection,
            assessmentDate);

        Assert.False(result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1000)]
    public void NewPolicy_InvalidSumInsured_ShouldThrow(
        int sumInsured)
    {
        Assert.Throws<PolicyValidationException>(
            () => CreatePolicy(sumInsured));
    }

    [Fact]
    public void NewPolicy_InvalidDates_ShouldThrow()
    {
        Assert.Throws<PolicyValidationException>(() =>
            new PolicyEntity(
                CustomerId,
                "POL-TEST-002",
                CoverageType.IncomeProtection,
                500000m,
                EndDate,
                StartDate));
    }

    [Fact]
    public void IsEligible_OnCoverageStartDate_ShouldReturnTrue()
    {
        var policy = CreatePolicy();

        Assert.True(policy.IsEligible(
            CustomerId,
            CoverageType.IncomeProtection,
            StartDate));
    }

    [Fact]
    public void IsEligible_OnCoverageEndDate_ShouldReturnTrue()
    {
        var policy = CreatePolicy();

        Assert.True(policy.IsEligible(
            CustomerId,
            CoverageType.IncomeProtection,
            EndDate));
    }
}
