using Microsoft.AspNetCore.Http;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using NSubstitute;
using System.Text.Json;

namespace SimpleAuctions.Tests.Endpoints;
public class PlatformEndpointsTests
{
    [Fact]
    public async Task TM_PLAT_01_GetAllPlatforms_ReturnsOk_WithPlatforms()
    {
        // Given
        var platformsRepo = Substitute.For<IPlatformRepository>();
        var platforms = new List<Platform>
        {
            new(1, "Nintendo Switch"),
            new(2, "PlayStation 3"),
            new(3, "Game Boy")
        };

        platformsRepo.GetAll().Returns(platforms);

        // When
        IResult result = await PlatformEndpoints.GetAllPlatformsAsync(platformsRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);

        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);

        Assert.Equal(3, json.GetArrayLength());
    }
}