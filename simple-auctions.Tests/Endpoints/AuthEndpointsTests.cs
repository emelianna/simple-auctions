using Microsoft.AspNetCore.Http;
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using NSubstitute;
using Microsoft.AspNetCore.Identity;
using System.Diagnostics.CodeAnalysis;

namespace SimpleAuctions.Tests.Endpoints;

public class AuthEndpointsTests
{
    [Theory]
    [InlineData("TM-AUTH-04", "", "Test1234!")]
    [InlineData("TM-AUTH-05", "testlogin@example.test", "")]
    [InlineData("TM-AUTH-06", "testlogin@example.test", "     ")]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM-id visas i testresultatet")]
    public async Task EmptyOrWhiteSpaceInput_ReturnsBadRequest(
        string tmId,
        string email,
        string password)
    {
        // Setup
        var context = new DefaultHttpContext();
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();
        // Given
        var data = new LoginDto(email, password);
        // When
        IResult result = await AuthEndpoints.LoginUserAsync(data, context, repository, hasher);
        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);

        await repository.DidNotReceive().GetByEmail(Arg.Any<string>());
    }
}