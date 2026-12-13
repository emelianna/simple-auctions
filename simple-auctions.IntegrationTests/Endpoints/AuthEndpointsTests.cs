using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using SimpleAuctions.DTOs;
using SimpleAuctions.IntegrationTests.Infrastructure;

namespace SimpleAuctions.IntegrationTests.Endpoints;

public class AuthEndpointsTests : DatabaseTestBase
{
    [Fact]
    public async Task TM_AUTH_11_NoCookie_ReturnsUnauthorized()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        // The client has never logged in, so it has no session cookie.
        // When
        using var response = await client.GetAsync("/api/auth/login");
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TM_AUTH_01_ValidCredentials_ReturnsUserAndStartsSession()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        var email = "testlogin@example.test";
        var password = "Test1234!";
        int userId = await Database.CreateUserAsync(email, password);
        // When
        using var response = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var userJson = json.GetProperty("user");
        Assert.Equal(userId, userJson.GetProperty("id").GetInt32());
        Assert.Equal(email, userJson.GetProperty("email").GetString());
        Assert.False(userJson.TryGetProperty("passwordHash", out _));

        string setCookie = string.Join(";", response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("SimpleAuctions.Session=", setCookie);

        using var checkResponse = await client.GetAsync("/api/auth/login");
        Assert.Equal(HttpStatusCode.OK, checkResponse.StatusCode);

        var checkJson = await checkResponse.Content.ReadFromJsonAsync<JsonElement>();
        var checkUserJson = checkJson.GetProperty("user");
        Assert.True(checkJson.GetProperty("authenticated").GetBoolean());
        Assert.Equal(userId, checkUserJson.GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task TM_AUTH_02_WrongPassword_ReturnsUnauthorized()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        var email = "testlogin@example.test";
        var password = "Test1234!";
        var wrongPassword = "FelLosenord1!";
        await Database.CreateUserAsync(email, password);
        // When
        using var response = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, wrongPassword));
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        string body = await response.Content.ReadAsStringAsync();
        Assert.Empty(body);

        Assert.False(response.Headers.Contains("Set-Cookie"));

        using var checkResponse = await client.GetAsync("/api/auth/login");
        Assert.Equal(HttpStatusCode.Unauthorized, checkResponse.StatusCode);
    }

    [Fact]
    public async Task TM_AUTH_03_UnknownEmail_ReturnsUnauthorized()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        var email = "testlogin@example.test";
        var password = "Test1234!";
        var unknownEmail = "finnsinte@example.test";
        await Database.CreateUserAsync(email, password);
        // When
        using var response = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(unknownEmail, password));
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        string body = await response.Content.ReadAsStringAsync();
        Assert.Empty(body);

        Assert.False(response.Headers.Contains("Set-Cookie"));

        using var checkResponse = await client.GetAsync("/api/auth/login");
        Assert.Equal(HttpStatusCode.Unauthorized, checkResponse.StatusCode);
    }

    [Fact]
    public async Task TM_AUTH_12_AfterLogin_ReturnsAuthenticatedUser()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        var email = "testlogin@example.test";
        var password = "Test1234!";
        int userId = await Database.CreateUserAsync(email, password);
        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
        // Guard: checking that login succeeded
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        // When
        using var response = await client.GetAsync("/api/auth/login");
        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.GetProperty("authenticated").GetBoolean());
        var userJson = json.GetProperty("user");
        Assert.Equal(userId, userJson.GetProperty("id").GetInt32());
        Assert.Equal(email, userJson.GetProperty("email").GetString());
        Assert.False(userJson.TryGetProperty("passwordHash", out _));
    }

    [Fact]
    public async Task TM_AUTH_13_AfterLogout_ReturnsUnauthorized()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        var email = "testlogin@example.test";
        var password = "Test1234!";
        await Database.CreateUserAsync(email, password);
        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
        // Guard: checking that login succeeded
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        using var logoutResponse = await client.DeleteAsync("/api/auth/login");
        // Guard: checking that logout succeeded
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        // When
        using var response = await client.GetAsync("/api/auth/login");
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TM_AUTH_14_AfterRestart_ReturnsUnauthorized()
    {
        // Given
        // Logged in on factory A, then factory A is shut down
        // and factory B starts (= API restart).
        // No Setup: the factories are part of the scenario, not just tools.
        string sessionCookie;
        using (var factoryA = new ApiFactory(Database))
        {
            using var clientA = factoryA.CreateClient();
            var email = "testlogin@example.test";
            var password = "Test1234!";
            await Database.CreateUserAsync(email, password);
            using var loginResponse = await clientA.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
            // Guard: checking that login succeeded
            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            string setCookieA = string.Join(";", loginResponse.Headers.GetValues("Set-Cookie"));
            // Guard: checks that there is a cookie to send
            Assert.Contains("SimpleAuctions.Session=", setCookieA);

            sessionCookie = setCookieA.Split(';')[0];
        }

        using var factoryB = new ApiFactory(Database);
        using var clientB = factoryB.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = false,
            BaseAddress = new Uri("https://localhost")
        });
        // When
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/login");
        request.Headers.Add("Cookie", sessionCookie);
        using var response = await clientB.SendAsync(request);
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TM_AUTH_15_InvalidCookie_ReturnsUnauthorized()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = false,
            BaseAddress = new Uri("https://localhost")
        });
        // Given
        // cookie value the server never created.
        string invalidCookie = "SimpleAuctions.Session=abc123";
        // When
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/login");
        request.Headers.Add("Cookie", invalidCookie);
        using var response = await client.SendAsync(request);
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        string body = await response.Content.ReadAsStringAsync();
        Assert.Empty(body);

        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task TM_AUTH_16_UserDeletedDuringSession_ReturnsUnauthorized()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        var email = "testlogin@example.test";
        var password = "Test1234!";
        int userId = await Database.CreateUserAsync(email, password);
        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
        // Guard: checking that login succeeded
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        int deletedRows = await Database.DeleteUserAsync(userId);
        // Guard: exactly one user was deleted
        Assert.Equal(1, deletedRows);
        // When
        using var response = await client.GetAsync("/api/auth/login");
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TM_AUTH_17_FailedLoginAfterSuccess_KeepsSession()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        var email = "testlogin@example.test";
        var password = "Test1234!";
        var wrongPassword = "FelLosenord1!";
        int userId = await Database.CreateUserAsync(email, password);
        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login",
            new LoginDto(email, password));
        // Guard: checking that login succeeded
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        // When
        using var failedLoginResponse = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginDto(email, wrongPassword));
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, failedLoginResponse.StatusCode);

        // Current behavior: a failed login keeps the existing session.
        // Not decided yet (decision card, point 6). If the group changes it,
        // the GET below should return 401 and the test be renamed ..._ClearsSession.
        using var checkResponse = await client.GetAsync("/api/auth/login");
        Assert.Equal(HttpStatusCode.OK, checkResponse.StatusCode);

        var json = await checkResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.GetProperty("authenticated").GetBoolean());
        var userJson = json.GetProperty("user");
        Assert.Equal(userId, userJson.GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task TM_AUTH_18_OldCookieAfterLogout_ReturnsUnauthorized()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        using var manualCookieClient = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                HandleCookies = false,
                BaseAddress = new Uri("https://localhost")
            });
        // Given
        var email = "testlogin@example.test";
        var password = "Test1234!";
        await Database.CreateUserAsync(email, password);
        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login",
        new LoginDto(email, password));
        // Guard: checking that login succeeded
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        string setCookie = string.Join(";",
        loginResponse.Headers.GetValues("Set-Cookie"));
        // Guard: checks that there is a cookie to send
        Assert.Contains("SimpleAuctions.Session=", setCookie);

        string sessionCookie = setCookie.Split(';')[0];

        using var logoutResponse = await client.DeleteAsync("/api/auth/login");
        // Guard: checking that logout succeeded
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        // When
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/login");
        request.Headers.Add("Cookie", sessionCookie);
        using var response = await manualCookieClient.SendAsync(request);
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TM_AUTH_19_Logout_ReturnsNoContent_ClearSessionAndDeleteCookieTest()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        var email = "testlogout@example.test";
        var password = "Test1234!";
        await Database.CreateUserAsync(email, password);

        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        // When
        using var response = await client.DeleteAsync("/api/auth/login");
        // Then
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        string body = await response.Content.ReadAsStringAsync();
        Assert.Empty(body);

        string setCookie = string.Join(";", response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("SimpleAuctions.Session=", setCookie);
        Assert.Contains("expires=thu, 01 jan 1970", setCookie, StringComparison.OrdinalIgnoreCase); 
    }

    [Fact]
    public async Task TM_AUTH_21_Logout_ReturnsNoContent_WhenCalledWithoutActiveSession()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        // The client has never logged in
        // When
        using var response = await client.DeleteAsync("/api/auth/login");
        // Then
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        string body = await response.Content.ReadAsStringAsync();
        Assert.Empty(body);

        string setCookie = string.Join(";", response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("SimpleAuctions.Session=", setCookie);
        Assert.Contains("expires=thu, 01 jan 1970", setCookie, StringComparison.OrdinalIgnoreCase); 
    }

    [Fact]
    public async Task TM_AUTH_20_AfterLogout_CheckSession_ReturnsUnauthorized()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        var email = "testlogout@example.test";
        var password = "Test1234!";
        await Database.CreateUserAsync(email, password);

        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        using var logoutResponse = await client.DeleteAsync("/api/auth/login");
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        // When
        using var response = await client.GetAsync("/api/auth/login");
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }  

    [Fact]
    public async Task TM_AUTH_22_OldCookieAfterLogout_CheckSession_ReturnsUnauthorized()
    {
        // Setup 
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });
        // Given
        // user logs in - saved cookie
        var email = "testlogout@example.test";
        var password = "Test1234!";
        await Database.CreateUserAsync(email, password);

        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        string setCookie = loginResponse.Headers.GetValues("Set-Cookie").First();
        string oldCookie = setCookie.Split(';')[0];

        // user log out - delete cookie
        using var logoutRequest = new HttpRequestMessage(HttpMethod.Delete, "/api/auth/login");
        logoutRequest.Headers.Add("Cookie", oldCookie);
        using var logoutResponse = await client.SendAsync(logoutRequest);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        // When
        // try to reuse an old cookie
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/login");
        request.Headers.Add("Cookie", oldCookie);
        using var response = await client.SendAsync(request);
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TM_AUTH_10_MissingBody_ReturnsBadRequest()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var developmentFactory = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var client = developmentFactory.CreateClient();
        // Given
        // No user is needed, since the request stops before the handler
        // When
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login");
        using var response = await client.SendAsync(request);
        // Then
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task TM_AUTH_23_SqlInjectionInEmail_ReturnsUnauthorized()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        var email = "testlogin@example.test";
        var password = "Test1234!";
        // Classic SQL injection: with string concatenation this would match every user.
        var injectedEmail = "' OR '1'='1";
        await Database.CreateUserAsync(email, password);
        // The correct password is used on purpose: if the email were injectable,
        // the query would return the seeded user and the login would succeed (200).
        // When
        using var response = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(injectedEmail, password));
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        string body = await response.Content.ReadAsStringAsync();
        Assert.Empty(body);

        Assert.False(response.Headers.Contains("Set-Cookie"));

        using var checkResponse = await client.GetAsync("/api/auth/login");
        Assert.Equal(HttpStatusCode.Unauthorized, checkResponse.StatusCode);
    }
}
