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
}