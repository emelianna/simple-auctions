using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.DTOs;

namespace SimpleAuctions.Repositories;

public class AuctionRepository(IConfiguration configuration) : IAuctionRepository
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Auction>> GetAll(string? sort = null, string? status = null, int? platformId = null)
    {
        // Only fixed column names are used in ORDER BY, never the user's text (prevents SQL injection)
        string orderBy = sort switch
        {
            "endTime" => "a.end_time, a.id",
            // Price is the highest bid, auctions without bids come last
            "price" => "MAX(b.amount) IS NULL, MAX(b.amount), a.id",
            _ => "a.id"
        };

        // Only ongoing auctions are shown if no valid status is given
        string statusFilter = status switch
        {
            "Sold" => "Sold",
            "Ended" => "Ended",
            "Cancelled" => "Cancelled",
            _ => "Ongoing"
        };

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand($"""
            SELECT a.id, a.platform_id, a.name, a.description, a.end_time, a.seller_id, a.start_amount, a.buy_now, a.status
            FROM auctions a
            LEFT JOIN bids b ON b.auction_id = a.id
            WHERE a.status = @status
            AND (@platform_id IS NULL OR a.platform_id = @platform_id)
            GROUP BY a.id, a.name, a.end_time, a.seller_id
            ORDER BY {orderBy};
            """, connection);
        command.Parameters.AddWithValue("@status", statusFilter);
        command.Parameters.AddWithValue("@platform_id", platformId);
        await using var reader = await command.ExecuteReaderAsync();
        List<Auction> auctions = [];
        while (await reader.ReadAsync())
            auctions.Add(ReadAuction(reader));
        return auctions;
    }

    public async Task<Auction?> GetById(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            @"SELECT a.id, a.platform_id, a.name, a.description, a.end_time, a.seller_id, a.start_amount, a.buy_now, a.status
            FROM auctions a
            WHERE a.id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadAuction(reader) : null;
    }

    public async Task<Auction> Create(int platformId, string name, DateTimeOffset endTime, int sellerId, string? description = null, decimal startAmount = 1, decimal? buyNowAmount = null)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            INSERT INTO auctions (platform_id, name, description, start_amount, buy_now, end_time, seller_id)
            VALUES (@platform_id, @name, @description, @start_amount, @buy_now, @end, @seller);
            """, connection);
        command.Parameters.AddWithValue("@platform_id", platformId);
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@description", description);
        command.Parameters.AddWithValue("@start_amount", startAmount);
        command.Parameters.AddWithValue("@buy_now", buyNowAmount);
        command.Parameters.AddWithValue("@end", endTime.UtcDateTime);
        command.Parameters.AddWithValue("@seller", sellerId);
        
        await command.ExecuteNonQueryAsync();
        return new Auction(checked((int)command.LastInsertedId), name, endTime.ToUniversalTime(), sellerId, description,
            StartAmount: startAmount, BuyNow: buyNowAmount, PlatformId: platformId, Status: "Ongoing");
    }

    public async Task<List<Auction>> GetByBidder(int buyerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            SELECT DISTINCT a.id, a.platform_id, a.name, a.description, a.end_time, a.seller_id, a.start_amount, a.buy_now, a.status
            FROM auctions a
            JOIN bids b ON b.auction_id = a.id
            WHERE b.buyer_id = @buyerId
            ORDER BY a.id;
            """, connection);
        command.Parameters.AddWithValue("@buyerId", buyerId);
        await using var reader = await command.ExecuteReaderAsync();
        List<Auction> auctions = [];
        while (await reader.ReadAsync())
            auctions.Add(ReadAuction(reader));
        return auctions;
    }

    private static Auction ReadAuction(MySqlDataReader reader) => new(
        reader.GetInt32("id"), reader.GetString("name"), new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("end_time"), DateTimeKind.Utc)),
        reader.GetInt32("seller_id"), reader.IsDBNull(reader.GetOrdinal("description")) ? null : reader.GetString("description"), reader.GetDecimal("start_amount"),
        reader.IsDBNull(reader.GetOrdinal("buy_now")) ? null : reader.GetDecimal("buy_now"), reader.IsDBNull(reader.GetOrdinal("platform_id")) ? null : reader.GetInt32("platform_id"), 
        reader.IsDBNull(reader.GetOrdinal("status")) ? null : reader.GetString("status"));

    public async Task<List<MyAuctionDto>> GetBySeller(int sellerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
                                                SELECT a.id, a.platform_id, a.name, a.description, a.end_time, 
                                                    COUNT(b.id) AS bid_count, MAX(b.amount) AS current_price, a.buy_now, a.status
                                                FROM auctions a
                                                LEFT JOIN bids b ON b.auction_id = a.id
                                                WHERE a.seller_id = @sellerId
                                                GROUP BY a.id, a.name, a.end_time, a.status
                                                ORDER BY a.id;
                                                """, connection);
        command.Parameters.AddWithValue("@sellerId", sellerId);
        await using var reader = await command.ExecuteReaderAsync();
        List<MyAuctionDto> auctions = [];
        while (await reader.ReadAsync())
        {
            auctions.Add(new MyAuctionDto(
                reader.GetInt32("id"),
                reader.GetInt32("platform_id"),
                reader.GetString("name"),
                new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("end_time"), DateTimeKind.Utc)),
                reader.GetInt32("bid_count"),
                reader.IsDBNull(reader.GetOrdinal("current_price")) ? null : reader.GetDecimal("current_price"),
                reader.GetString("status"),
                reader.IsDBNull(reader.GetOrdinal("description")) ? null : reader.GetString("description"),
                reader.IsDBNull(reader.GetOrdinal("buy_now")) ? null : reader.GetDecimal("buy_now")));
        }
        return auctions;
    }
    
    // Check and update in one statement, so two admins cannot cancel at the same time
    public async Task<bool> Cancel(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "UPDATE auctions SET status = 'Cancelled' WHERE id = @id AND status = 'Ongoing';", connection);
        command.Parameters.AddWithValue("@id", id);
        int rowsChanged = await command.ExecuteNonQueryAsync();
        return rowsChanged == 1;
    }

    public async Task<string?> GetStatus(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT status FROM auctions WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);
        return await command.ExecuteScalarAsync() as string;
    }
}
