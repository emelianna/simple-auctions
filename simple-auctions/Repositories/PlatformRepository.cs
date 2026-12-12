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

    public async Task<bool> Exists(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM platforms WHERE id = @id;", connection);

        command.Parameters.AddWithValue("@id", id);
        var result = await command.ExecuteScalarAsync();
        int count = Convert.ToInt32(result);
        return count > 0;
    }

    private static Platform ReadPlatform(MySqlDataReader reader) => new(
        reader.GetInt32("id"), reader.GetString("name"));
    
}