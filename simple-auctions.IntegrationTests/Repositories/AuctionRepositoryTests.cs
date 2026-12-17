
using MySqlConnector;
using SimpleAuctions.IntegrationTests.Infrastructure;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.IntegrationTests.Repositories;

public class AuctionRepositoryTests : DatabaseTestBase
{
    [Fact]
    public async Task TM_AUC_10_Create_SavesAuctionInDatabase()
    {
        // Setup
        var repository = new AuctionRepository(Database.CreateConfiguration());
        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int platformId = await Database.GetPlatformIdAsync();
        // When
        Auction auction = await repository.Create(platformId, "An old synth", DateTimeOffset.UtcNow.AddDays(1), sellerId);
        // Then
        Assert.True(auction.Id > 0);

        Auction? savedAuction = await repository.GetById(auction.Id);
        Assert.NotNull(savedAuction);
        Assert.Equal(auction.Id, savedAuction.Id);
        Assert.Equal("An old synth", savedAuction.Name);
        Assert.Equal(sellerId, savedAuction.SellerId);
    }

    [Fact]
    public async Task TM_MYBID_03_GetByBidder_ReturnsOnlyAuctionsUserBidOn_IncludingEnded()
    {
        // Setup: a seller, a bidder and another bidder
        int sellerId = await Database.CreateUserAsync("saljare@test.test", "Test1234");
        int bidderId = await Database.CreateUserAsync("budgivare@test.test", "Test1234");
        int otherId = await Database.CreateUserAsync("annan@test.test", "Test1234");

        int ongoingId = await Database.CreateAuctionAsync("Pågående", DateTime.UtcNow.AddDays(1), sellerId);
        int endedId = await Database.CreateAuctionAsync("Avslutad", DateTime.UtcNow.AddDays(-1), sellerId);
        int notMineId = await Database.CreateAuctionAsync("Inte budat", DateTime.UtcNow.AddDays(1), sellerId);

        await Database.CreateBidAsync(ongoingId, bidderId, 100);
        await Database.CreateBidAsync(ongoingId, bidderId, 200); // two bids on the same auction
        await Database.CreateBidAsync(endedId, bidderId, 50);
        await Database.CreateBidAsync(notMineId, otherId, 300);  // someone else's bid

        var repository = new AuctionRepository(Database.CreateConfiguration());

        // When
        var result = await repository.GetByBidder(bidderId);

        // Then: only the two auctions the bidder bid on, each one once
        var ids = result.Select(a => a.Id).OrderBy(id => id).ToList();
        Assert.Equal(new[] { ongoingId, endedId }.OrderBy(id => id), ids);
    }

    [Fact]
    public async Task TM_MYAUC_03_GetBySeller_ReturnsAllOwnAuctions_InAllStates()
    {
        // Setup: a seller, a bidder and another seller
        int sellerId = await Database.CreateUserAsync("saljare@test.test", "Test1234");
        int bidderId = await Database.CreateUserAsync("budgivare@test.test", "Test1234");
        int otherSellerId = await Database.CreateUserAsync("annan@test.test", "Test1234");

        // The seller's auctions in all four states
        int notStartedId = await Database.CreateAuctionAsync("Ej påbörjad", DateTime.UtcNow.AddDays(1), sellerId);
        int ongoingId = await Database.CreateAuctionAsync("Pågående", DateTime.UtcNow.AddDays(1), sellerId);
        int endedWithBidsId = await Database.CreateAuctionAsync("Avslutad med bud", DateTime.UtcNow.AddDays(-1), sellerId);
        int endedNoBidsId = await Database.CreateAuctionAsync("Avslutad utan bud", DateTime.UtcNow.AddDays(-1), sellerId);

        // Someone else's auction that the seller has bid on (must not count as the seller's own)
        int otherId = await Database.CreateAuctionAsync("Annans auktion", DateTime.UtcNow.AddDays(1), otherSellerId);

        await Database.CreateBidAsync(ongoingId, bidderId, 100);
        await Database.CreateBidAsync(ongoingId, bidderId, 150); // two bids, the highest is 150
        await Database.CreateBidAsync(endedWithBidsId, bidderId, 200);
        await Database.CreateBidAsync(otherId, sellerId, 300);

        var repository = new AuctionRepository(Database.CreateConfiguration());

        // When
        var result = await repository.GetBySeller(sellerId);

        // Then: exactly the seller's four auctions, not the other seller's
        var ids = result.Select(a => a.Id).OrderBy(id => id).ToList();
        Assert.Equal(new[] { notStartedId, ongoingId, endedWithBidsId, endedNoBidsId }.OrderBy(id => id), ids);

        // Then: correct bid count and highest bid for each auction
        var notStarted = result.Single(a => a.Id == notStartedId);
        Assert.Equal(0, notStarted.BidCount);
        Assert.Null(notStarted.CurrentPrice);

        var ongoing = result.Single(a => a.Id == ongoingId);
        Assert.Equal(2, ongoing.BidCount);
        Assert.Equal(150m, ongoing.CurrentPrice);

        var endedWithBids = result.Single(a => a.Id == endedWithBidsId);
        Assert.Equal(1, endedWithBids.BidCount);
        Assert.Equal(200m, endedWithBids.CurrentPrice);

        var endedNoBids = result.Single(a => a.Id == endedNoBidsId);
        Assert.Equal(0, endedNoBids.BidCount);
        Assert.Null(endedNoBids.CurrentPrice);
    }
    [Fact]
    public async Task TM_MYAUC_06_GetBySeller_ReturnsStatusForEachAuction()
    {
        // Setup: one seller with two auctions
        int sellerId = await Database.CreateUserAsync("seller06@test.test", "Test1234");
        int ongoingId = await Database.CreateAuctionAsync("Ongoing auction", DateTime.UtcNow.AddDays(1), sellerId);
        int cancelledId = await Database.CreateAuctionAsync("Cancelled auction", DateTime.UtcNow.AddDays(1), sellerId);

        // Given: an admin has cancelled the second auction
        await Database.SetAuctionStatusAsync(cancelledId, "Cancelled");

        var repository = new AuctionRepository(Database.CreateConfiguration());

        // When
        var result = await repository.GetBySeller(sellerId);

        // Then: each auction shows its own status from the database
        Assert.Equal("Ongoing", result.Single(a => a.Id == ongoingId).Status);
        Assert.Equal("Cancelled", result.Single(a => a.Id == cancelledId).Status);
    }

    [Fact]
    public async Task TM_MYAUC_07_GetBySeller_ReturnsPlatformDescriptionAndBuyNow()
    {
        // Setup: a seller with one auction that has platform, description and buy now
        var repository = new AuctionRepository(Database.CreateConfiguration());
        int sellerId = await Database.CreateUserAsync("seller07@test.test", "Test1234!");
        int platformId = await Database.GetPlatformIdAsync();
        Auction created = await repository.Create(platformId, "Synth with buy now", DateTimeOffset.UtcNow.AddDays(1), sellerId,
            description: "Small scratches on the lid", startAmount: 100m, buyNowAmount: 500.25m);

        // When
        var result = await repository.GetBySeller(sellerId);

        // Then: the seller's list shows the saved values
        var auction = Assert.Single(result);
        Assert.Equal(created.Id, auction.Id);
        Assert.Equal(platformId, auction.PlatformId);
        Assert.Equal("Small scratches on the lid", auction.Description);
        Assert.Equal(500.25m, auction.BuyNow);
    }

    [Fact]
    public async Task TM_MYAUC_08_GetBySeller_WithoutDescriptionAndBuyNow_ReturnsNull()
    {
        // Setup: a seller with one auction without description and buy now
        var repository = new AuctionRepository(Database.CreateConfiguration());
        int sellerId = await Database.CreateUserAsync("seller08@test.test", "Test1234!");
        int platformId = await Database.GetPlatformIdAsync();
        await repository.Create(platformId, "Synth without buy now", DateTimeOffset.UtcNow.AddDays(1), sellerId);

        // When
        var result = await repository.GetBySeller(sellerId);

        // Then: platform is shown, description and buy now are empty (null)
        var auction = Assert.Single(result);
        Assert.Equal(platformId, auction.PlatformId);
        Assert.Null(auction.Description);
        Assert.Null(auction.BuyNow);
    }

    [Fact]
    public async Task TM_AUC_51_Create_SavesAuctionInDatabase_WhenDescriptionIsNotNull()
    {
        // Setup
        var repository = new AuctionRepository(Database.CreateConfiguration());
        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int platformId = await Database.GetPlatformIdAsync();
        string description = "This is some description";
        // When
        Auction auction = await repository.Create(platformId, "An old synth", DateTimeOffset.UtcNow.AddDays(1), sellerId, description);
        // Then
        Assert.True(auction.Id > 0);

        Auction? savedAuction = await repository.GetById(auction.Id);
        Assert.NotNull(savedAuction);
        Assert.Equal(auction.Id, savedAuction.Id);
        Assert.Equal("An old synth", savedAuction.Name);
        Assert.Equal(sellerId, savedAuction.SellerId);
        Assert.Equal(description, savedAuction.Description);
    }

    [Fact]
    public async Task TM_AUC_52_Create_SavesAuctionInDatabase_WhenDescriptionIsNull()
    {
        // Setup
        var repository = new AuctionRepository(Database.CreateConfiguration());
        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int platformId = await Database.GetPlatformIdAsync();
        string? description = null;
        // When
        Auction auction = await repository.Create(platformId, "An old synth", DateTimeOffset.UtcNow.AddDays(1), sellerId, description);
        // Then
        Assert.True(auction.Id > 0);

        Auction? savedAuction = await repository.GetById(auction.Id);
        Assert.NotNull(savedAuction);
        Assert.Equal(auction.Id, savedAuction.Id);
        Assert.Equal("An old synth", savedAuction.Name);
        Assert.Equal(sellerId, savedAuction.SellerId);
        Assert.Equal(description, savedAuction.Description);
    }

    [Fact]
    public async Task TM_ADM_04_Cancel_OngoingAuction_SetsStatusCancelled()
    {
        // Setup
        var repository = new AuctionRepository(Database.CreateConfiguration());

        // Given
        int sellerId = await Database.CreateUserAsync("cancel-seller@example.test", "Test1234!");
        int auctionId = await Database.CreateAuctionAsync("To be cancelled", DateTime.UtcNow.AddDays(1), sellerId);

        // When
        bool cancelled = await repository.Cancel(auctionId);

        // Then
        Assert.True(cancelled);
        var cancelledAuctions = await repository.GetAll(status: "Cancelled");
        Assert.Contains(cancelledAuctions, a => a.Id == auctionId);
    }

    [Theory]
    [InlineData("Ended")]
    [InlineData("Sold")]
    [InlineData("Cancelled")]
    public async Task TM_ADM_06_Cancel_NotOngoingAuction_ReturnsFalseAndKeepsStatus(string status)
    {
        // Setup
        var repository = new AuctionRepository(Database.CreateConfiguration());

        // Given
        int sellerId = await Database.CreateUserAsync($"cancel-{status}@example.test", "Test1234!");
        int auctionId = await Database.CreateAuctionAsync("Not ongoing", DateTime.UtcNow.AddDays(1), sellerId);
        await Database.SetAuctionStatusAsync(auctionId, status);

        // When
        bool cancelled = await repository.Cancel(auctionId);

        // Then
        Assert.False(cancelled);
        var auctionsWithSameStatus = await repository.GetAll(status: status);
        Assert.Contains(auctionsWithSameStatus, a => a.Id == auctionId);
    }
    
    [Fact]
    public async Task TM_ADM_07_Cancel_KeepsBidsOnAuction()
    {
        // Setup
        var auctions = new AuctionRepository(Database.CreateConfiguration());
        var bids = new BidRepository(Database.CreateConfiguration());

        // Given
        int sellerId = await Database.CreateUserAsync("cancel-bids-seller@example.test", "Test1234!");
        int bidderId = await Database.CreateUserAsync("cancel-bids-bidder@example.test", "Test1234!");
        int auctionId = await Database.CreateAuctionAsync("Cancelled with bids", DateTime.UtcNow.AddDays(1), sellerId);
        await Database.CreateBidAsync(auctionId, bidderId, 100);
        await Database.CreateBidAsync(auctionId, bidderId, 200);

        // When
        bool cancelled = await auctions.Cancel(auctionId);

        // Then
        Assert.True(cancelled);
        var bidsAfterCancel = await bids.GetByAuction(auctionId);
        Assert.Equal(2, bidsAfterCancel.Count);
    }

    [Theory]
    [InlineData("Ongoing")]
    [InlineData("Cancelled")]
    public async Task TM_ADM_08_GetStatus_ReturnsStatusFromDatabase(string status)
    {
        // Setup
        var repository = new AuctionRepository(Database.CreateConfiguration());

        // Given
        int sellerId = await Database.CreateUserAsync($"status-{status}@example.test", "Test1234!");
        int auctionId = await Database.CreateAuctionAsync("Status", DateTime.UtcNow.AddDays(1), sellerId);
        await Database.SetAuctionStatusAsync(auctionId, status);

        // When
        string? result = await repository.GetStatus(auctionId);

        // Then
        Assert.Equal(status, result);
    }

    [Fact]
    public async Task TM_AUC_72_GetById_ReturnsStartAmountBuyNowPlatformAndStatus()
    {
        // Setup
        var repository = new AuctionRepository(Database.CreateConfiguration());
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int platformId = await Database.GetPlatformIdAsync();
        Auction created = await repository.Create(platformId, "Synth with buy now", DateTimeOffset.UtcNow.AddDays(1), sellerId,
            startAmount: 200.50m, buyNowAmount: 900.50m);

        // When
        Auction? auction = await repository.GetById(created.Id);

        // Then: the values saved in the database are returned
        Assert.NotNull(auction);
        Assert.Equal(200.50m, auction.StartAmount);
        Assert.Equal(900.50m, auction.BuyNow);
        Assert.Equal(platformId, auction.PlatformId);
        Assert.Equal("Ongoing", auction.Status);
    }

    [Fact]
    public async Task TM_AUC_73_GetAll_ReturnsStartAmountBuyNowPlatformAndStatus()
    {
        // Setup: one auction without buy now
        var repository = new AuctionRepository(Database.CreateConfiguration());
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int platformId = await Database.GetPlatformIdAsync();
        await repository.Create(platformId, "Synth without buy now", DateTimeOffset.UtcNow.AddDays(1), sellerId, startAmount: 50m);

        // When
        List<Auction> auctions = await repository.GetAll();

        // Then: buy now is empty (null) when the seller did not set it
        Auction auction = Assert.Single(auctions);
        Assert.Equal(50m, auction.StartAmount);
        Assert.Null(auction.BuyNow);
        Assert.Equal(platformId, auction.PlatformId);
        Assert.Equal("Ongoing", auction.Status);
    }

    [Fact]
    public async Task TM_AUC_74_GetByBidder_ReturnsStartAmountBuyNowPlatformAndStatus()
    {
        // Setup: a seller, a bidder and one auction the bidder has bid on
        var repository = new AuctionRepository(Database.CreateConfiguration());
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int bidderId = await Database.CreateUserAsync("bidder@example.test", "Test1234!");
        int platformId = await Database.GetPlatformIdAsync();
        Auction created = await repository.Create(platformId, "Synth with bids", DateTimeOffset.UtcNow.AddDays(1), sellerId,
            startAmount: 120.75m, buyNowAmount: 500.25m);
        await Database.CreateBidAsync(created.Id, bidderId, 150m);

        // When
        List<Auction> auctions = await repository.GetByBidder(bidderId);

        // Then: the auction the bidder bid on comes back with all saved values
        Auction auction = Assert.Single(auctions);
        Assert.Equal(created.Id, auction.Id);
        Assert.Equal(120.75m, auction.StartAmount);
        Assert.Equal(500.25m, auction.BuyNow);
        Assert.Equal(platformId, auction.PlatformId);
        Assert.Equal("Ongoing", auction.Status);
    }
}
