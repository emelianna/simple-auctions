using System.Diagnostics.CodeAnalysis;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests.Rules;

public class AuctionRulesTests
{
    [Theory]
    [InlineData("TM-AUC-54", -5)]
    [InlineData("TM-AUC-54", 0)]
    [InlineData("TM-AUC-54", 0.99)]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
    public void ValidateStartAmount_BelowOne_ReturnsError(string tmId, decimal startAmount)
    {
        // When
        var result = AuctionRules.ValidateStartAmount(startAmount);

        // Then
        Assert.Equal("Start amount must be at least 1.", result);
    }

    [Theory]
    [InlineData("TM-AUC-55", 1)]
    [InlineData("TM-AUC-55", 100)]
    [InlineData("TM-AUC-55", 9999999999.99)]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
    public void ValidateStartAmount_OneOrMore_ReturnsNull(string tmId, decimal startAmount)
    {
        // When
        var result = AuctionRules.ValidateStartAmount(startAmount);

        // Then
        Assert.Null(result);
    }

    [Theory]
    [InlineData("TM-AUC-60", 1.001)]
    [InlineData("TM-AUC-60", 99.999)]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
    public void ValidateStartAmount_MoreThanTwoDecimals_ReturnsError(string tmId, decimal startAmount)
    {
        // When
        var result = AuctionRules.ValidateStartAmount(startAmount);

        // Then
        Assert.Equal("Start amount must have at most two decimal places.", result);
    }
    
    [Theory]
    [InlineData("TM-AUC-61", 10000000000)]
    [InlineData("TM-AUC-61", 99999999999)]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
    public void ValidateStartAmount_TooLargeForDatabase_ReturnsError(string tmId, decimal startAmount)
    {
        // When
        var result = AuctionRules.ValidateStartAmount(startAmount);

        // Then
        Assert.Equal("Start amount must be at most 9999999999.99.", result);
    }


}