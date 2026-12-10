using SimpleAuctions.IntegrationTests.Infrastructure;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.IntegrationTests.Repositories;

public class AuctionRepositoryTests : DatabaseTestBase
{
    [Fact]
    public async Task TM_MYBID_03_GetByBidder_ReturnsOnlyAuctionsUserBidOn_IncludingEnded()
    {
        // Setup: en säljare, en budgivare och en annan budgivare
        int sellerId = await Database.CreateUserAsync("saljare@test.test", "Test1234");
        int bidderId = await Database.CreateUserAsync("budgivare@test.test", "Test1234");
        int otherId = await Database.CreateUserAsync("annan@test.test", "Test1234");

        int ongoingId = await Database.CreateAuctionAsync("Pågående", DateTime.UtcNow.AddDays(1), sellerId);
        int endedId = await Database.CreateAuctionAsync("Avslutad", DateTime.UtcNow.AddDays(-1), sellerId);
        int notMineId = await Database.CreateAuctionAsync("Inte budat", DateTime.UtcNow.AddDays(1), sellerId);

        await Database.CreateBidAsync(ongoingId, bidderId, 100);
        await Database.CreateBidAsync(ongoingId, bidderId, 200); // två bud på samma auktion
        await Database.CreateBidAsync(endedId, bidderId, 50);
        await Database.CreateBidAsync(notMineId, otherId, 300);  // någon annans bud

        var repository = new AuctionRepository(Database.CreateConfiguration());

        // When
        var result = await repository.GetByBidder(bidderId);

        // Then: bara de två auktionerna budgivaren budat på, var och en en gång
        var ids = result.Select(a => a.Id).OrderBy(id => id).ToList();
        Assert.Equal(new[] { ongoingId, endedId }.OrderBy(id => id), ids);
    }

       [Fact]
    public async Task TM_MYAUC_03_GetBySeller_ReturnsAllOwnAuctions_InAllStates()
    {
        // Setup: en säljare, en budgivare och en annan säljare
        int sellerId = await Database.CreateUserAsync("saljare@test.test", "Test1234");
        int bidderId = await Database.CreateUserAsync("budgivare@test.test", "Test1234");
        int otherSellerId = await Database.CreateUserAsync("annan@test.test", "Test1234");

        // Säljarens auktioner i alla fyra lägen
        int notStartedId = await Database.CreateAuctionAsync("Ej påbörjad", DateTime.UtcNow.AddDays(1), sellerId);
        int ongoingId = await Database.CreateAuctionAsync("Pågående", DateTime.UtcNow.AddDays(1), sellerId);
        int endedWithBidsId = await Database.CreateAuctionAsync("Avslutad med bud", DateTime.UtcNow.AddDays(-1), sellerId);
        int endedNoBidsId = await Database.CreateAuctionAsync("Avslutad utan bud", DateTime.UtcNow.AddDays(-1), sellerId);

        // Någon annans auktion, där säljaren har budat (ska inte räknas som egen)
        int otherId = await Database.CreateAuctionAsync("Annans auktion", DateTime.UtcNow.AddDays(1), otherSellerId);

        await Database.CreateBidAsync(ongoingId, bidderId, 100);
        await Database.CreateBidAsync(ongoingId, bidderId, 150); // två bud, högsta är 150
        await Database.CreateBidAsync(endedWithBidsId, bidderId, 200);
        await Database.CreateBidAsync(otherId, sellerId, 300);

        var repository = new AuctionRepository(Database.CreateConfiguration());

        // When
        var result = await repository.GetBySeller(sellerId);

        // Then: exakt säljarens fyra auktioner, inte den andras
        var ids = result.Select(a => a.Id).OrderBy(id => id).ToList();
        Assert.Equal(new[] { notStartedId, ongoingId, endedWithBidsId, endedNoBidsId }.OrderBy(id => id), ids);

        // Then: rätt antal bud och högsta bud för varje auktion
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
}