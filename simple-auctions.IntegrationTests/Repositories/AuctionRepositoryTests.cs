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
        // When
        Auction auction = await repository.Create("En gammal synt", DateTimeOffset.UtcNow.AddDays(1), sellerId);
        // Then
        Assert.True(auction.Id > 0);

        Auction? savedAuction = await repository.GetById(auction.Id);
        Assert.NotNull(savedAuction);
        Assert.Equal(auction.Id, savedAuction.Id);
        Assert.Equal("En gammal synt", savedAuction.Name);
        Assert.Equal(sellerId, savedAuction.SellerId);

    }
}