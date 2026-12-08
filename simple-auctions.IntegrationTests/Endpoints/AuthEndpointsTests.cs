using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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
        using var logoutReponse = await client.SendAsync(logoutRequest);
        Assert.Equal(HttpStatusCode.NoContent, logoutReponse.StatusCode);
        // When
        // try to reuse an old cookie
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/login");
        request.Headers.Add("Cookie", oldCookie);
        using var response = await client.SendAsync(request);
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}