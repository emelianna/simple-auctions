using MySqlConnector;
using SimpleAuctions.IntegrationTests.Infrastructure;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.IntegrationTests.Repositories;

public class UserRepositoryTests : DatabaseTestBase
{
    [Fact]
    public async Task TM_USER_02_Create_DuplicateEmail_ThrowsDuplicateKey() // Create the same email twice
    {
        // Setup
        var repository = new UserRepository(Database.CreateConfiguration()); // Replaces the old TestDb field
        await repository.Create("dublett@test.test", "hash1");

        // When
        var ex = await Assert.ThrowsAsync<MySqlException>(
            () => repository.Create("dublett@test.test", "hash2"));

        // Then
        Assert.Equal(1062, ex.Number);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TM_ADM_02_IsAdmin_ReturnsValueFromDatabase(bool isAdmin)
    {
        // Setup
        var repository = new UserRepository(Database.CreateConfiguration());

        // Given
        var userId = await Database.CreateUserAsync($"admin-{isAdmin}@test.test", "hash", isAdmin);

        // When
        var result = await repository.IsAdmin(userId);

        // Then
        Assert.Equal(isAdmin, result);
    }
}