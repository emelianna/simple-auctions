using System.Diagnostics.CodeAnalysis;
using SimpleAuctions.Rules;
namespace SimpleAuctions.Tests.Rules;
public class PlatformRulesTests
{
    [Fact]
    public void TM_PLAT_03_Validate_PlatformIdPositive_ReturnsTrue()
    {
        // Setup
        int platformId = 1;
        // When
        var result = PlatformRules.Validate(platformId);
        // Then
        Assert.True(result);
    }

    [Theory]
    [InlineData("TM-PLAT-03", 0)]
    [InlineData("TM-PLAT-03", -2)]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
    public void Validate_PlatformIdZeroOrNegative_ReturnsFalse(string tmId, int platformId)
    {
        // When
        var result = PlatformRules.Validate(platformId);
        // Then
        Assert.False(result);
    }
}