using MySqlConnector;
using SimpleAuctions.IntegrationTests.Infrastructure;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.IntegrationTests.Repositories;

public class BidRepositoryTests : DatabaseTestBase
{
    private readonly BidRepository repository;

    public BidRepositoryTests()
    {
        repository = new BidRepository(Database.CreateConfiguration());
    }

    private async Task<long> Sql(string query)
    {
        await using var connection = new MySqlConnection(Database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(query, connection);
        await command.ExecuteNonQueryAsync();
        return command.LastInsertedId;
    }

    private async Task<object?> Scalar(string query)
    {
        await using var connection = new MySqlConnection(Database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(query, connection);
        return await command.ExecuteScalarAsync(); 
    }

    [Fact]
    public async Task TM_BID_02_GetByAuction_ReturnsBidsHighestFirst()
    {
        // Setup
        var userId = await Sql("INSERT INTO users (email, password_hash) VALUES ('it@test.test', 'x');");
        var auctionId = await Database.CreateAuctionAsync("Test game", DateTime.UtcNow.AddDays(1), (int)userId);
        await Sql($"INSERT INTO bids (amount, time, buyer_id, auction_id) VALUES (100, NOW(), {userId}, {auctionId}), (300, NOW(), {userId}, {auctionId}), (200, NOW(), {userId}, {auctionId});");

        // When
        var bids = await repository.GetByAuction((int)auctionId);

        // Then
        Assert.Equal(3, bids.Count);
        Assert.Equal(300m, bids[0].Amount);
        Assert.Equal(200m, bids[1].Amount);
        Assert.Equal(100m, bids[2].Amount);
    }

    [Fact]
    public async Task TM_BID_03_GetByAuction_NoBids_ReturnsEmptyList()
    {
        // Setup
        var userId = await Sql("INSERT INTO users (email, password_hash) VALUES ('it@test.test', 'x');");
        var auctionId = await Database.CreateAuctionAsync("Game without bids", DateTime.UtcNow.AddDays(1), (int)userId);

        // When
        var bids = await repository.GetByAuction((int)auctionId);

        // Then
        Assert.Empty(bids);
    }

    [Fact]
    public async Task TM_BID_05_Create_EqualToHighestBid_ReturnsErrorAndSavesNothing()
    {
        // Setup
        var userId = await Sql("INSERT INTO users (email, password_hash) VALUES ('it@test.test', 'x');");
        var bidderId = await Sql("INSERT INTO users (email, password_hash) VALUES ('it2@test.test', 'x');");
        var auctionId = await Database.CreateAuctionAsync("Test game", DateTime.UtcNow.AddDays(1), (int)userId);
        await Sql($"INSERT INTO bids (amount, time, buyer_id, auction_id) VALUES (100, NOW(), {bidderId}, {auctionId}), (300, NOW(), {bidderId}, {auctionId}), (200, NOW(), {bidderId}, {auctionId});");

        // When
        var (bid, error, found) = await repository.Create((int)auctionId, 300m, (int)bidderId);

        // Then
        Assert.True(found);
        Assert.Null(bid);
        Assert.Equal("Bid must be at least 5% higher than the highest bid.", error);
        Assert.Equal(3, (await repository.GetByAuction((int)auctionId)).Count);
    }

    [Fact]
    public async Task TM_BID_14_Create_AfterEndTime_ReturnsErrorAndSavesNothing()
    {
        // Setup
        var userId = await Database.CreateUserAsync("ended@test.test", "Test1234!");
        var auctionId = await Database.CreateAuctionAsync("Ended auction", DateTime.UtcNow.AddMinutes(-1), userId);

        // When
        var (bid, error, found) = await repository.Create(auctionId, 500m, userId);

        // Then
        Assert.True(found);
        Assert.Null(bid);
        Assert.Equal("Auction has ended.", error);
        Assert.Empty(await repository.GetByAuction(auctionId));
    }

    [Fact]
    public async Task TM_BID_21_Create_SellerBidsOnOwnAuction_ReturnsErrorAndSavesNothing()
    {
        // Setup
        var userId = await Database.CreateUserAsync("seller@test.test", "Test1234!");
        var auctionId = await Database.CreateAuctionAsync("Ongoing auction", DateTime.UtcNow.AddDays(1), userId);

        // When
        var (bid, error, found) = await repository.Create(auctionId, 500m, userId);

        // Then
        Assert.True(found);
        Assert.Null(bid);
        Assert.Equal("Sellers cannot bid on their own auction.", error);
        Assert.Empty(await repository.GetByAuction(auctionId));
    }

    [Fact]
    public async Task TM_BID_20_Create_AuctionNotOngoing_ReturnsErrorAndSavesNothing()
    {
        // Setup
        var userId = await Database.CreateUserAsync("seller@test.test", "Test1234!");
        var bidderId = await Database.CreateUserAsync("bidder@test.test", "Test1234!");
        var auctionId = await Database.CreateAuctionAsync("Sold auction", DateTime.UtcNow.AddDays(1), userId);
        await Sql($"UPDATE auctions SET status = 'Sold' WHERE id = {auctionId}");

        // When
        var (bid, error, found) = await repository.Create(auctionId, 500m, bidderId);

        // Then
        Assert.True(found);
        Assert.Null(bid);
        Assert.Equal("Auction is not ongoing.", error);
        Assert.Empty(await repository.GetByAuction(auctionId));
    }

    [Fact]
    public async Task TM_BID_15_Create_BuyNowBid_SavesBidAndSetsAuctionSold()
    {
        // Setup
        var userId = await Database.CreateUserAsync("seller@test.test", "Test1234!");
        var bidderId = await Database.CreateUserAsync("bidder@test.test", "Test1234!");
        var auctionId = await Database.CreateAuctionAsync("Update to sold", DateTime.UtcNow.AddDays(1), userId);
        await Sql($"UPDATE auctions SET buy_now = 500.00 WHERE id = {auctionId}");

        // When
        var (bid, error, found) = await repository.Create(auctionId, 500m, bidderId);

        // Then
        var status = await Scalar($"SELECT status FROM auctions WHERE id = {auctionId}");
        
        Assert.True(found);
        Assert.NotNull(bid);
        Assert.Null(error);
        Assert.NotEmpty(await repository.GetByAuction(auctionId));
        Assert.Equal("Sold", status);
    }

    [Fact]
    public async Task TM_BID_16_Create_BuyNowBidAboveBuyNowPrice_SavesBuyNowPrice()
    {
        // Setup
        var userId = await Database.CreateUserAsync("seller@test.test", "Test1234!");
        var bidderId = await Database.CreateUserAsync("bidder@test.test", "Test1234!");
        var auctionId = await Database.CreateAuctionAsync("Update to sold", DateTime.UtcNow.AddDays(1), userId);
        await Sql($"UPDATE auctions SET buy_now = 500.00 WHERE id = {auctionId}");

        // When
        var (bid, error, found) = await repository.Create(auctionId, 600m, bidderId);

        // Then
        var status = await Scalar($"SELECT status FROM auctions WHERE id = {auctionId}");
        var savedBid = Assert.Single(await repository.GetByAuction(auctionId));

        Assert.True(found);
        Assert.NotNull(bid);
        Assert.Null(error);
        Assert.Equal("Sold", status);
        Assert.Equal(500m, savedBid.Amount);
    }

    [Fact]
    public async Task TM_BID_17_Create_NormalBid_SavesBidAndKeepsAuctionOngoing()
    {
        // Setup
        var userId = await Database.CreateUserAsync("seller@test.test", "Test1234!");
        var bidderId = await Database.CreateUserAsync("bidder@test.test", "Test1234!");
        var auctionId = await Database.CreateAuctionAsync("Normal auction without buyNow", DateTime.UtcNow.AddDays(1), userId);

        // When
        var (bid, error, found) = await repository.Create(auctionId, 100m, bidderId);

        // Then
        var status = await Scalar($"SELECT status FROM auctions WHERE id = {auctionId}");
        var savedBid = Assert.Single(await repository.GetByAuction(auctionId));

        Assert.True(found);
        Assert.NotNull(bid);
        Assert.Null(error);
        Assert.Equal("Ongoing", status);
        Assert.Equal(100m, savedBid.Amount);
    }

    [Fact]
    public async Task TM_BID_23_Create_FirstBidBelowStartAmount_ReturnsErrorAndSavesNothing()
    {
        // Setup
        var userId = await Database.CreateUserAsync("seller@test.test", "Test1234!");
        var bidderId = await Database.CreateUserAsync("bidder@test.test", "Test1234!");
        var auctionId = await Database.CreateAuctionAsync("Auction with start amount", DateTime.UtcNow.AddDays(1), userId);
        await Sql($"UPDATE auctions SET start_amount = 100 WHERE id = {auctionId}");

        // When
        var (bid, error, found) = await repository.Create(auctionId, 50m, bidderId);

        // Then
        Assert.True(found);
        Assert.Null(bid);
        Assert.Equal("Bid must be at least the start amount.", error);
        Assert.Empty(await repository.GetByAuction(auctionId));
    }
    [Fact]
    public async Task TM_BID_24_Create_TwoBidsAtTheSameTime_OnlyOneIsSaved()
    {
        // Setup: two buyers bid the same amount at the same time on several auctions.
        // Without a lock both bids usually pass the 5 % rule, so we repeat it to make the test reliable.
        const int rounds = 10;
        var sellerId = await Database.CreateUserAsync("seller@test.test", "Test1234!");
        var buyerOneId = await Database.CreateUserAsync("buyer1@test.test", "Test1234!");
        var buyerTwoId = await Database.CreateUserAsync("buyer2@test.test", "Test1234!");

        for (int round = 1; round <= rounds; round++)
        {
            var auctionId = await Database.CreateAuctionAsync($"Race auction {round}", DateTime.UtcNow.AddDays(1), sellerId);

            // When: both bids are sent at the same time
            var results = await Task.WhenAll(
                repository.Create(auctionId, 110m, buyerOneId),
                repository.Create(auctionId, 110m, buyerTwoId));

            // Then: only one bid is saved, the other one gets the 5 % error
            Assert.Single(await repository.GetByAuction(auctionId));
            Assert.Single(results, r => r.Bid is not null);
            Assert.Single(results, r => r.Error == "Bid must be at least 5% higher than the highest bid.");
        }
    }
        [Fact]
    public async Task TM_BID_25_Create_TwoBuyNowBidsAtTheSameTime_OnlyOneIsSaved()
    {
        // Setup: two buyers use buy now on the same auction at the same time.
        // We repeat it on several auctions, because the timing is not the same every time.
        const int rounds = 10;
        var sellerId = await Database.CreateUserAsync("seller@test.test", "Test1234!");
        var buyerOneId = await Database.CreateUserAsync("buyer1@test.test", "Test1234!");
        var buyerTwoId = await Database.CreateUserAsync("buyer2@test.test", "Test1234!");

        for (int round = 1; round <= rounds; round++)
        {
            var auctionId = await Database.CreateAuctionAsync($"Buy now race {round}", DateTime.UtcNow.AddDays(1), sellerId);
            await Sql($"UPDATE auctions SET buy_now = 500.00 WHERE id = {auctionId}");

            // When: both buy now bids are sent at the same time
            var results = await Task.WhenAll(
                repository.Create(auctionId, 500m, buyerOneId),
                repository.Create(auctionId, 500m, buyerTwoId));

            // Then: only one bid is saved, the auction is sold and the other buyer gets the status error
            var status = await Scalar($"SELECT status FROM auctions WHERE id = {auctionId}");
            Assert.Single(await repository.GetByAuction(auctionId));
            Assert.Equal("Sold", status);
            Assert.Single(results, r => r.Bid is not null);
            Assert.Single(results, r => r.Error == "Auction is not ongoing.");
        }
    }
   
    
}