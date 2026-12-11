using SimpleAuctions.Rules;
namespace SimpleAuctions.Tests.Rules;
public class PlatformRulesTests
{
    [Fact]
    public void Validate_PlatformIdPositive_ReturnsTrue()
    {
        // Setup
        int platformId = 1;
        // When
        var result = PlatformRules.Validate(platformId);
        // Then
        Assert.True(result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void Validate_PlatformIdZeroOrNegative_ReturnsFalse(int platformId)
    {
        // When
        var result = PlatformRules.Validate(platformId);
        // Then
        Assert.False(result);
    }
}