using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using SimpleAuctions.IntegrationTests.Infrastructure;

namespace SimpleAuctions.IntegrationTests.Endpoints;

public class AuthEndpointsTests
{
    [Fact]
    public async Task TM_AUTH_11_NoCookie_ReturnsUnauthorized()
    {
        // Setup
        var database = new TestDatabase();
        using var factory = new ApiFactory(database);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        // Given
        // The client has never logged in, so it has no session cookie.
        // When
        using var response = await client.GetAsync("/api/auth/login");
        // Then
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}