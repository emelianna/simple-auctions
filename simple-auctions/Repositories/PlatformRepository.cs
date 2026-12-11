using MySqlConnector;
using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public class PlatformRepository(IConfiguration configuration) : IPlatformRepository
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Platform>> GetAll()
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT id, name FROM platforms ORDER BY id;", connection);
        await using var reader = await command.ExecuteReaderAsync();
        List<Platform> platforms = [];
        while (await reader.ReadAsync())
            platforms.Add(ReadPlatform(reader));
        return platforms;
    }
    private static Platform ReadPlatform(MySqlDataReader reader) => new(
        reader.GetInt32("id"), reader.GetString("name"));
    
}