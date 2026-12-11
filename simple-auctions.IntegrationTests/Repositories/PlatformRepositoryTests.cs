using SimpleAuctions.IntegrationTests.Infrastructure;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.IntegrationTests.Repositories;

public class PlatformRepositoryTests : DatabaseTestBase
{
    private readonly PlatformRepository repository;

    public PlatformRepositoryTests()
    {
        repository = new PlatformRepository(Database.CreateConfiguration());
    }

    [Fact]
    public async Task TM_PLAT_01_GetAll_PlatformsExist_ReturnsAllPlatforms()
    {
        // Setup
        var repository = new PlatformRepository(Database.CreateConfiguration());
        // When
        List<Platform> platforms = await repository.GetAll();
        // Then
        Assert.NotEmpty(platforms);
        Assert.Contains(platforms, platform => platform.Name == "Game Boy");
    }

}