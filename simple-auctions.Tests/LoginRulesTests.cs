using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class LoginRulesTests
{
    [Fact]
    public void TM_AUTH_04_EmptyEmail_ReturnsError()
    {
        // Arrange
        string email = "";
        string password = "Test1234!";
        // Act
        string? error = LoginRules.Validate(email, password);
        // Assert
        Assert.NotNull(error);
    }
}
