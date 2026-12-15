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

    [Fact]
    public async Task TM_USER_23_PasswordAtMinLength_ReturnsCreated()
    {
        //setup
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();

        hasher.HashPassword(Arg.Any<User>(), Arg.Any<string>()).Returns("hash");

        repository.Create("test23@example.com", "hash")
            .Returns(Task.FromResult(new User(1, "test23@example.com", "hash")));

        string password = "abcdefgh"; // 8 characters: exactly at the lower limit
        Assert.Equal(8, password.Length);
        var data = new CreateUserDto("test23@example.com", password);

        //when
        var result = await UserEndpoints.CreateUserAsync(data, repository, hasher);

        //then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(201, statusResult.StatusCode);

        await repository.Received(1).Create("test23@example.com", "hash");
    }
   
    [Theory]
    [InlineData("test3example.com", "Hemligt123")] // TM-USER-03
    [InlineData("test6@example.com", "")]          // TM-USER-07
    [InlineData("test22@example.com", "abcdefg")]  // TM-USER-22, 7 characters: just below the lower limit
    [InlineData("", "Hemligt123")]                 // TM-USER-13
    [InlineData("test13@example.com", null)]       // TM-USER-14
    public async Task CreateUser_InvalidInput_ReturnsBadRequest(string email, string? password)
    {
        //setup
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();
        var data = new CreateUserDto(email, password!);

        //when
        var result = await UserEndpoints.CreateUserAsync(data, repository, hasher);

        //then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(400, statusResult.StatusCode);

        await repository.DidNotReceive().Create(Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task TM_USER_12_PasswordAboveMaxLength_ReturnsBadRequest()
    {
        //setup
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();

        string password = new string('a', 129); // 129 characters: just above the upper limit
        Assert.Equal(129, password.Length);
        var data = new CreateUserDto("test12@example.com", password);

        //when
        var result = await UserEndpoints.CreateUserAsync(data, repository, hasher);

        //then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(400, statusResult.StatusCode);

        await repository.DidNotReceive().Create(Arg.Any<string>(), Arg.Any<string>());
    }
}