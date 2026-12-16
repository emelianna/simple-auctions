
using System.Diagnostics.CodeAnalysis;
namespace SimpleAuctions.Tests.Rules;
using SimpleAuctions.Rules;

public class UserRulesTests
{
    private const string ExpectedError = "A valid email and password (8–128 characters) are required.";
    
    // Valid (expects null) 

    [Theory]
    [InlineData("TM-USER-01", "test2@example.com", "Hemligt123")]
    [InlineData("TM-USER-23", "test23@example.com", "abcdefgh")] // 8 characters: exactly at the lower limit
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
    public void Validate_ValidInput_ReturnsNull(string tmId, string email, string password)
    {
        //when
        string? result = UserRules.Validate(email, password);

        //then
        Assert.Null(result);
    }

    [Fact]
    public void TM_USER_09_EmailAtMaxLength_ReturnsNull()
    {
        //setup
        string email = "test8@" + new string('n', 248);
        Assert.Equal(254, email.Length);

        //when
        string? result = UserRules.Validate(email, "Hemligt123");

        //then
        Assert.Null(result);
    }

    [Fact]
    public void TM_USER_11_PasswordAtMaxLength_ReturnsNull()
    {
        //setup
        string password = new string('a', 128);
        Assert.Equal(128, password.Length);

        //when
        string? result = UserRules.Validate("test11@example.com", password);

        //then
        Assert.Null(result);
    }

    // Invalid (expects an error message)

    [Theory]
    [InlineData("TM-USER-03", "test3example.com", "Hemligt123")]
    [InlineData("TM-USER-04", "test4@", "Hemligt123")]
    [InlineData("TM-USER-05", "@example.com", "Hemligt123")]
    [InlineData("TM-USER-06", "test5@example.com", "    ")]
    [InlineData("TM-USER-07", "test6@example.com", "")]
    [InlineData("TM-USER-08", "test7@example.com", "a")] // 1 character: was accepted before the 8-character rule
    [InlineData("TM-USER-22", "test22@example.com", "abcdefg")] // 7 characters: just below the lower limit
    [InlineData("TM-USER-13", "", "Hemligt123")]
    [InlineData("TM-USER-14", "test13@example.com", null)]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
    public void Validate_InvalidInput_ReturnsError(string tmId, string email, string? password)
    {
        //when
        string? result = UserRules.Validate(email, password);

        //then
        Assert.Equal(ExpectedError, result);
    }

    [Fact]
    public void TM_USER_10_EmailAboveMaxLength_ReturnsError()
    {
        //setup
        string email = "test10@" + new string('n', 248); // creates a string of the letter n repeated 248 times
        Assert.Equal(255, email.Length);

        //when
        string? result = UserRules.Validate(email, "Hemligt123");

        //then
        Assert.Equal(ExpectedError, result);
    }

    [Fact]
    public void TM_USER_12_PasswordAboveMaxLength_ReturnsError()
    {
        //setup
        string password = new string('a', 129);
        Assert.Equal(129, password.Length);

        //when
        string? result = UserRules.Validate("test12@example.com", password);

        //then
        Assert.Equal(ExpectedError, result);
    }
}