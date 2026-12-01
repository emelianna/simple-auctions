

namespace SimpleAuctions.Tests;
using SimpleAuctions.Rules;

public class UserRulesTests
{
    [Theory]
    [InlineData("test2@example.com", "Hemligt123")] // TM-USER-01
    [InlineData("test7@example.com", "a")] //TM-USER-08
    [InlineData("test8@nnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnn" +
                "nnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnn" +
                "nnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnn" +
                "nnnnnnnnnnnnnnnnnnnnnnnnnnnn", "Hemligt123")] // TM-USER-09
    [InlineData("test11@example.com", "passwordxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx" +
                                      "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx" +
                                      "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")] //TM-USER-11

    public void Validate_ValidInput_ReturnsNull(string email, string password)
    {
        //setup: data from InlineData 
        
        //when
        string? result = UserRules.Validate(email, password);
        
        //then
        Assert.Null(result);
    }

    [Theory]
    [InlineData("test3example.com", "Hemligt123")] // TM-USER-03
    [InlineData("test4@", "Hemligt123")] // TM-USER-04
    [InlineData("@example.com", "Hemligt123")] // TM-USER-05
    [InlineData("test5@example.com", "    ")] // TM-USER-06
    [InlineData("test6@example.com", "")] // TM-USER-07
    [InlineData("test10@nnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnn" +
                "nnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnn" +
                "nnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnn" +
                "nnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnn" +
                "nnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnn", "Hemligt123")] // TM-USER-10
    [InlineData("test12@example.com", "passwordxxxxxxxxxxxxxxxxxxxx" +
                                      "xxxxxxxxxxxxxxxxxxxxxxxxxxxx" +
                                      "xxxxxxxxxxxxxxxxxxxxxxxxxxxx" +
                                      "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")] // TM-USER-12
    [InlineData("", "Hemligt123")] // TM-USER-13
    [InlineData("test13@example.com", null)] // TM-USER-14

    public void Validate_InvalidInput_ReturnsError(string email, string? password)
    {
        //setup: data from InlineData 
        
        //when
        string? result = UserRules.Validate(email, password);
        
        //then
        Assert.NotNull(result);   
    }
    
   
}