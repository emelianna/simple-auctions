using SimpleAuctions.Rules;
namespace SimpleAuctions.Tests;
public class BidRulesTests
{
    [Fact]
    public void Validate_SmallestValidAmount_ReturnsNull()
    {
        // Setup
        decimal amount = 0.01m;
        // When
        var result = BidRules.Validate(amount);
        // Then
        Assert.Null(result);
    }
    [Fact]
    public void TM_BID_05_Validate_BelowFivePercentOverHighest_ReturnsError()
    {
        // Setup
        decimal highestBid = 100m;
        decimal amount = 104.99m;
        // when 
        var result = BidRules.Validate(amount, highestBid);
        // Then
        Assert.Equal("Bid must be at least 5% higher than the highest bid.", result);
    }
    [Fact]
    public void Validate_ExactlyFivePrecentOverHighest_ReturnsNull()
    {
        // Setup
        decimal highestBid = 100m;
        decimal amount = 105;
        // When
        var result = BidRules.Validate(amount, highestBid);
        // Then
        Assert.Null(result);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-10)]
    public void TM_BID_07_08_Validate_ZeroOrNegativeAmount_ReturnsError(int amount)
    {
        // When
        var result = BidRules.Validate(amount);

        // Then
        Assert.Equal("Amount must be greater than zero.", result);
    }
}
