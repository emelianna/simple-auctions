using MySqlConnector;
using SimpleAuctions.IntegrationTests.Infrastructure;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.IntegrationTests.Repositories;

public class UserRepositoryTests : DatabaseTestBase
{
    [Fact]
    public async Task TM_USER_02_Create_DuplicateEmail_ThrowsDuplicateKey() //Skapa samma email två ggr
    {
        // Setup
        var repository = new UserRepository(Database.CreateConfiguration()); //Ersätter fältet TestDb
        await repository.Create("dublett@test.test", "hash1");

        // When
        var ex = await Assert.ThrowsAsync<MySqlException>(
            () => repository.Create("dublett@test.test", "hash2"));

        // Then
        Assert.Equal(1062, ex.Number);
    }
}