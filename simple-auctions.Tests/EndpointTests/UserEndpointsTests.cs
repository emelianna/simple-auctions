using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using NSubstitute;
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests.Endpoints;

public class UserEndpointsTests
{
    [Fact]
    public async Task CreateUser_ValidInput_ReturnsCreatedWithUser()
    {
        //setup
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();

        hasher.HashPassword(Arg.Any<User>(), Arg.Any<string>()).Returns("hash");

        repository.Create("test1@example.com", "hash")
            .Returns(Task.FromResult(new User(1, "test1@example.com", "hash")));

        var data = new CreateUserDto("test1@example.com", "Hemligt123");
        
        //when
        var result = await UserEndpoints.CreateUserAsync(data, repository, hasher);

        //then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(201, statusResult.StatusCode);

        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        Assert.Equal(new UserResponseDto(1, "test1@example.com"), valueResult.Value);

        await repository.Received(1).Create("test1@example.com", "hash");
    }
}