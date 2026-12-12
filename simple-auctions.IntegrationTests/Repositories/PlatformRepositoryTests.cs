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

    [Fact]
    public async Task TM_PLAT_04_GetPlatformId_PlatformsIdExist_ReturnsTrue()
    {
        // Setup
        var repository = new PlatformRepository(Database.CreateConfiguration());
        var id = 1;
        // When
        var result = await repository.Exists(id);
        // Then
        Assert.True(result);
    }

    [Fact]
    public async Task TM_PLAT_04_GetPlatformId_PlatformsIdNotExist_ReturnsFalse()
    {
        // Setup
        var repository = new PlatformRepository(Database.CreateConfiguration());
        var id = 999;
        // When
        var result = await repository.Exists(id);
        // Then
        Assert.False(result);
    }
}