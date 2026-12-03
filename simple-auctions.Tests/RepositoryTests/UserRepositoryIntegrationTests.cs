using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests.RepositoryTests;

public class UserRepositoryIntegrationTests
{
    private static readonly string TestDb =
        Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
        ?? throw new InvalidOperationException("Set the TEST_DB_CONNECTION environment variable.");
    
    private readonly UserRepository repository;

    public UserRepositoryIntegrationTests()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = TestDb
            })
            .Build();

        repository = new UserRepository(config); //adressen till databasen
    }
    private static async Task Sql(string query)
    {
        await using var connection = new MySqlConnection(TestDb);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(query, connection);
        await command.ExecuteNonQueryAsync();
    }
    [Fact]
    public async Task TM_USER_02_Create_DuplicateEmail_ThrowsDuplicateKey()
    {
        // Setup
        await Sql("DELETE FROM bids; DELETE FROM auctions; DELETE FROM users;"); //tömmer databasen
        await repository.Create("dublett@test.test", "hash1");

        // When
        var ex = await Assert.ThrowsAsync<MySqlException>(
            () => repository.Create("dublett@test.test", "hash2"));

        // Then
        Assert.Equal(1062, ex.Number);
    }
}