using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Models;

namespace SimpleAuctions.IntegrationTests.Infrastructure;

public class TestDatabase
{
    public string ConnectionString { get; }

    public TestDatabase()
    {
        ConnectionString = Environment.GetEnvironmentVariable(
            "SIMPLE_AUCTIONS_TEST_CONNECTION_STRING")
            ?? throw new InvalidOperationException(
                "Missing test database connection string.");

        var settings = new MySqlConnectionStringBuilder(ConnectionString);

        if (settings.Database != "simple_auctions_test" ||
            settings.UserID != "auctionuser_test")
        {
            throw new InvalidOperationException(
                "Integration test must use simple_auctions_test and auctionuser_test");
        }
    }

    public IConfiguration CreateConfiguration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = ConnectionString
            })
            .Build();
    }

    public async Task ResetAsync()
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var bidsCommand = new MySqlCommand(
            "DELETE FROM bids;", connection);
        await bidsCommand.ExecuteNonQueryAsync();

        await using var auctionsCommand = new MySqlCommand(
            "DELETE FROM auctions;", connection);
        await auctionsCommand.ExecuteNonQueryAsync();

        await using var usersCommand = new MySqlCommand(
            "DELETE FROM users;", connection);
        await usersCommand.ExecuteNonQueryAsync();
    }

    public async Task<int> CreateUserAsync(string email, string password, bool isAdmin = false)
    {
        var hasher = new PasswordHasher<User>();
        var user = new User(0, email, "");
        var passwordHash = hasher.HashPassword(user, password);

        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            """
            INSERT INTO users (email, password_hash, is_admin)
            VALUES (@email, @password_hash, @is_admin);
            """, connection);

        command.Parameters.AddWithValue("@email", email);
        command.Parameters.AddWithValue("@password_hash", passwordHash);
        command.Parameters.AddWithValue("@is_admin", isAdmin);

        await command.ExecuteNonQueryAsync();

        return checked((int)command.LastInsertedId);
    }

    public async Task<int> DeleteUserAsync(int id)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            "DELETE FROM users WHERE id = @id;", connection);

        command.Parameters.AddWithValue("@id", id);

        return await command.ExecuteNonQueryAsync();
    }

    public async Task<int> CreateAuctionAsync(string name, DateTime endTimeUtc, int sellerId, string? description = null)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            @"
            INSERT INTO auctions (platform_id, name, description, created_at, end_time, seller_id)
            VALUES ((SELECT MIN(id) FROM platforms), @name, @description, @created_at, @end_time, @seller_id);", connection);

        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@description", description);
        command.Parameters.AddWithValue("@end_time", endTimeUtc);
        command.Parameters.AddWithValue("@seller_id", sellerId);
        command.Parameters.AddWithValue("@created_at", endTimeUtc.AddDays(-1));

        await command.ExecuteNonQueryAsync();

        return checked((int)command.LastInsertedId);
    }

    public async Task<int> CreateBidAsync(int auctionId, int buyerId, decimal amount)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            @"
            INSERT INTO bids (amount, time, buyer_id, auction_id)
            VALUES (@amount, @time, @buyer_id, @auction_id);", connection);
        
        command.Parameters.AddWithValue("@amount", amount);
        command.Parameters.AddWithValue("@time", DateTime.UtcNow);
        command.Parameters.AddWithValue("@buyer_id", buyerId);
        command.Parameters.AddWithValue("@auction_id", auctionId);

        await command.ExecuteNonQueryAsync();

        return checked((int)command.LastInsertedId);
        
    }

    public async Task<int> GetPlatformIdAsync()
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            @"SELECT MIN(id) FROM platforms;", connection);

        var platformId = await command.ExecuteScalarAsync();

        return Convert.ToInt32(platformId);
    }

    public async Task SetAuctionStatusAsync(int auctionId, string status)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            @"UPDATE auctions SET status = @status WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@status", status);
        command.Parameters.AddWithValue("@id", auctionId);

        await command.ExecuteNonQueryAsync();
    }

    public async Task SetAuctionPlatformAsync(int auctionId, int platformId)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            @"UPDATE auctions SET platform_id = @platform_id WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@platform_id", platformId);
        command.Parameters.AddWithValue("@id", auctionId);

        await command.ExecuteNonQueryAsync();
    }

    public async Task<decimal> GetStartAmountAsync(int auctionId)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            "SELECT start_amount FROM auctions WHERE id = @id;", connection);

        command.Parameters.AddWithValue("@id", auctionId);

        return Convert.ToDecimal(await command.ExecuteScalarAsync());
    }

    public async Task<decimal?> GetBuyNowAmountAsync(int auctionId)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            "SELECT buy_now FROM auctions WHERE id = @id;", connection);

        command.Parameters.AddWithValue("@id", auctionId);
        var amount = await command.ExecuteScalarAsync();
        return amount is null or DBNull ? null : Convert.ToDecimal(amount);
    }
}
