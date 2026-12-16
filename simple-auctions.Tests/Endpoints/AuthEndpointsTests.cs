using Microsoft.AspNetCore.Http;
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using NSubstitute;
using Microsoft.AspNetCore.Identity;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace SimpleAuctions.Tests.Endpoints;

public class AuthEndpointsTests
{
    private const string ExpectedError = "A valid email and password are required.";

    private static string CreateEmail(int length)
    {
        const string domain = "@example.test";
        return new string('a', length - domain.Length) + domain;
    }

    [Theory]
    [InlineData("TM-AUTH-04", "", "Test1234!")]
    [InlineData("TM-AUTH-05", "testlogin@example.test", "")]
    [InlineData("TM-AUTH-06", "testlogin@example.test", "     ")]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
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


        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);
        Assert.Equal(ExpectedError, json.GetProperty("message").GetString());
    }

    [Theory]
    [InlineData("TM-AUTH-08", 255, 12)]
    [InlineData("TM-AUTH-09", 22, 129)]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
    public async Task TooLongInput_ReturnsBadRequest(
        string tmId,
        int emailLength,
        int passwordLength)
    {
        // Setup
        var context = new DefaultHttpContext();
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();
        // Given
        var data = new LoginDto(CreateEmail(emailLength),
            new string('a', passwordLength));
        // Guard: checking test data length
        Assert.Equal(emailLength, data.Email.Length);
        Assert.Equal(passwordLength, data.Password.Length);
        // When
        IResult result = await AuthEndpoints.LoginUserAsync(data, context, repository, hasher);
        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
        await repository.DidNotReceive().GetByEmail(Arg.Any<string>());

        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);
        Assert.Equal(ExpectedError, json.GetProperty("message").GetString());
    }

    [Theory]
    [InlineData("TM-AUTH-07", 254, 12)]
    [InlineData("TM-AUTH-09", 22, 128)]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
    public async Task InputAtMaxLength_PassesValidation(
    string tmId,
    int emailLength,
    int passwordLength)
    {
        // Setup
        var context = new DefaultHttpContext();
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();
        // Given
        var data = new LoginDto(CreateEmail(emailLength),
            new string('a', passwordLength));
        // Guard: checking test data length
        Assert.Equal(emailLength, data.Email.Length);
        Assert.Equal(passwordLength, data.Password.Length);
        // When
        IResult result = await AuthEndpoints.LoginUserAsync(data, context, repository, hasher);
        // Then
        // No user in the fake -> 401. The important part:
        // The credentials pass the validation (not status code 400)
        // and the repository is called.
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
        await repository.Received(1).GetByEmail(data.Email);
    }

    [Fact]
    public async Task TM_AUTH_02_WrongPassword_ReturnsUnauthorized()
    {
        // Setup
        var context = new DefaultHttpContext();
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();
        // Given
        var user = new User(1, "testlogin@example.test", "fake-hash");
        repository.GetByEmail("testlogin@example.test").Returns(user);
        hasher.VerifyHashedPassword(user, user.PasswordHash, "FelLosenord1!")
            .Returns(PasswordVerificationResult.Failed);
        var data = new LoginDto("testlogin@example.test", "FelLosenord1!");
        // When
        IResult result = await AuthEndpoints.LoginUserAsync(data, context, repository, hasher);
        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
        hasher.Received(1).VerifyHashedPassword(user, user.PasswordHash, "FelLosenord1!");
    }

    [Fact]
    public async Task TM_AUTH_03_UnknownEmail_ReturnsUnauthorized()
    {
        // Setup
        var context = new DefaultHttpContext();
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();
        // Given
        repository.GetByEmail("finnsinte@example.test").Returns((User?)null);
        var data = new LoginDto("finnsinte@example.test", "Test1234!");
        // When
        IResult result = await AuthEndpoints.LoginUserAsync(data, context, repository, hasher);
        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
        // Unknown email is not hashed (|| short-circuits). Known and accepted timing difference.
        hasher.DidNotReceive().VerifyHashedPassword(Arg.Any<User>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task TM_AUTH_01_ValidCredentials_ReturnsOkAndSetsSession()
    {
        // Setup
        var context = new DefaultHttpContext();
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();
        var session = Substitute.For<ISession>();
        context.Session = session;
        // Given
        var user = new User(1, "testlogin@example.test", "fake-hash");
        repository.GetByEmail("testlogin@example.test").Returns(user);
        hasher.VerifyHashedPassword(user, user.PasswordHash, "Test1234!")
            .Returns(PasswordVerificationResult.Success);
        var data = new LoginDto("testlogin@example.test", "Test1234!");
        // When
        IResult result = await AuthEndpoints.LoginUserAsync(data, context, repository, hasher);
        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);
        session.Received(1).Set("UserId", Arg.Any<byte[]>());

        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);
        var userJson = json.GetProperty("user");
        Assert.Equal(user.Id, userJson.GetProperty("Id").GetInt32());
        Assert.Equal(user.Email, userJson.GetProperty("Email").GetString());
        Assert.False(userJson.TryGetProperty("PasswordHash", out _));
    }

    [Fact]
    public async Task TM_AUTH_11_NoUserIdInSession_ReturnsUnauthorized()
    {
        // Setup
        var context = new DefaultHttpContext();
        var repository = Substitute.For<IUserRepository>();
        var session = Substitute.For<ISession>();
        context.Session = session;
        // Given
        // The session has no UserId so no configuration is needed.
        // When
        IResult result = await AuthEndpoints.CheckCurrentLoginAsync(context, repository);
        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
        await repository.DidNotReceive().GetById(Arg.Any<int>());
    }

    [Fact]
    public async Task TM_AUTH_17_FailedLoginAfterSuccess_KeepsSession()
    {
        // Setup
        var context = new DefaultHttpContext();
        var repository = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher<User>>();
        var session = Substitute.For<ISession>();
        context.Session = session;
        // Given
        // User is already logged in, the session is not read, so no configuration is needed.
        var user = new User(1, "testlogin@example.test", "fake-hash");
        repository.GetByEmail("testlogin@example.test").Returns(user);
        hasher.VerifyHashedPassword(user, user.PasswordHash, "FelLosenord1!")
            .Returns(PasswordVerificationResult.Failed);
        var data = new LoginDto("testlogin@example.test", "FelLosenord1!");
        // When
        IResult result = await AuthEndpoints.LoginUserAsync(data, context, repository, hasher);
        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
        hasher.Received(1).VerifyHashedPassword(user, user.PasswordHash, "FelLosenord1!");

        session.DidNotReceive().Clear();
        session.DidNotReceive().Set("UserId", Arg.Any<byte[]>());
    }

    [Fact]
    public void TM_AUTH_19_Logout_ReturnsNoContent_ClearSessionAndDeleteCookieTest()
    {
        //Given
        var context = new DefaultHttpContext();
        var session = Substitute.For<ISession>();
        context.Session = session;
        //When
        IResult result = AuthEndpoints.Logout(context);
        //Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status204NoContent, statusResult.StatusCode);

        session.Received(1).Clear();

        string setCookie = context.Response.Headers.SetCookie.ToString();
        Assert.Contains("SimpleAuctions.Session=", setCookie);
        Assert.Contains("expires=Thu, 01 Jan 1970", setCookie);
    }

    [Fact]
    public void TM_AUTH_21_Logout_ReturnsNoContent_WhenCalledWithoutActiveSession()
    {
        //Given
        var context = new DefaultHttpContext();
        var session = Substitute.For<ISession>();
        context.Session = session;
        //When
        IResult firstResult = AuthEndpoints.Logout(context);
        IResult secondResult = AuthEndpoints.Logout(context);
        //Then
        var firstStatus = Assert.IsAssignableFrom<IStatusCodeHttpResult>(firstResult);
        var secondStatus = Assert.IsAssignableFrom<IStatusCodeHttpResult>(secondResult);
        Assert.Equal(StatusCodes.Status204NoContent, firstStatus.StatusCode);
        Assert.Equal(StatusCodes.Status204NoContent, secondStatus.StatusCode);
        session.Received(2).Clear();
    }
}