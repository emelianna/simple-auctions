using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class LoginRulesTests
{
    [Fact]
    public void TM_AUTH_04_EmptyEmail_ReturnsError()
    {
        // Given
        string email = "";
        string password = "Test1234!";
        // When
        string? error = LoginRules.Validate(email, password);
        // Then
        Assert.Equal("Email and password are required.", error);
    }

    [Fact]
    public void TM_AUTH_05_EmptyPassword_ReturnsError()
    {
        // Given
        string email = "testlogin@example.test";
        string password = "";
        // When
        string? error = LoginRules.Validate(email, password);
        // Then
        Assert.Equal("Email and password are required.", error);
    }

    [Fact]
    public void TM_AUTH_06_WhiteSpacePassword_ReturnsError()
    {
        // Given
        string email = "testlogin@example.test";
        string password = "     ";
        // When
        string? error = LoginRules.Validate(email, password);
        // Then
        Assert.Equal("Email and password are required.", error);
    }
}
