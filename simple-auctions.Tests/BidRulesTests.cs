using SimpleAuctions.Rules;
namespace SimpleAuctions.Tests;
public class BidRulesTests
{
    [Fact]
    public void TM_BID_07_Validate_AmountZero_ReturnsError()
    {
        // Setup
        decimal amount = 0;

        // When
        var result = BidRules.Validate(amount);

        // Then
        Assert.Equal("Amount must be greater than zero.", result);
    }
    [Fact]
    public void TM_BID_08_Validate_NegativeAmount_ReturnsError()
    {
        // Setup
        decimal amount = -10;
        // When
        var result = BidRules.Validate(amount);
        // Then
        Assert.Equal("Amount must be greater than zero.", result);
    }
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
}
