using Microsoft.AspNetCore.Http;
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using NSubstitute;
using Microsoft.AspNetCore.Identity;

namespace SimpleAuctions.Tests.Endpoints;

public class AuthEndpointsTests
{
    [Fact]
    public async Task TM_AUTH_04_EmptyEmail_ReturnsBadRequest()
    {
        // Setup
        var context = new DefaultHttpContext();
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();
        // Given
        var data = new LoginDto("", "Test1234!");
        // When
        IResult result = await AuthEndpoints.LoginUserAsync(data, context, repository, hasher);
        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(400, statusResult.StatusCode);

        await repository.DidNotReceive().GetByEmail(Arg.Any<string>());
    }
}