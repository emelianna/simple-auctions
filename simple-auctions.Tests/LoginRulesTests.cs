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

    [Fact]
    public void TM_AUTH_07_EmailAtMaxLength_ReturnsNull()
    {
        // Given
        string email = new string('a', 241) + "@example.test";
        string password = "Test1234!";
        // Guard: test data is exactly 254 characters.
        Assert.Equal(254, email.Length);
        // When
        string? error = LoginRules.Validate(email, password);
        // Then
        Assert.Null(error);
    }

    [Fact]
    public void TM_AUTH_08_EmailAboveMaxLength_ReturnsError()
    {
        // Given
        string email = new string('a', 242) + "@example.test";
        string password = "Test1234!";
        // Guard: test data is exactly 255 characters.
        Assert.Equal(255, email.Length);
        // When
        string? error = LoginRules.Validate(email, password);
        // Then
        Assert.Equal("Email and password are required.", error);
    }
}
