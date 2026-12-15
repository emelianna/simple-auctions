using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SimpleAuctions.IntegrationTests.Infrastructure;
using System.Diagnostics.CodeAnalysis;
using SimpleAuctions.DTOs;
using SimpleAuctions.Models;

namespace SimpleAuctions.IntegrationTests.Endpoints;

public class AuctionEndpointsTests : DatabaseTestBase
{
    [Fact]
    public async Task TM_AUC_03_OngoingAuctionNoBids_ReturnAuctionWithoutPriceOrWinner()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int auctionId = await Database.CreateAuctionAsync("Test game", DateTime.UtcNow.AddDays(1), sellerId);
        // When
        using var response = await client.GetAsync($"/api/auctions/{auctionId}");
        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(auctionId, json.GetProperty("id").GetInt32());
        Assert.False(json.GetProperty("ended").GetBoolean());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("currentPrice").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("winnerId").ValueKind);
        Assert.Equal(0, json.GetProperty("bids").GetArrayLength());
    }

    [Fact]
    public async Task TM_AUC_01_EndedAuctionWithBids_ReturnsHighestBidAsPriceAndWinner()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        //Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int auctionId = await Database.CreateAuctionAsync("Test game", DateTime.UtcNow.AddDays(-1), sellerId);
        int buyer1Id = await Database.CreateUserAsync("buyer1@example.test", "Test1234!");
        int buyer2Id = await Database.CreateUserAsync("buyer2@example.test", "Test1234!");
        await Database.CreateBidAsync(auctionId, buyer1Id, 150m);
        await Database.CreateBidAsync(auctionId, buyer2Id, 350m);
        // When
        using var response = await client.GetAsync($"/api/auctions/{auctionId}");
        //Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(auctionId, json.GetProperty("id").GetInt32());
        Assert.True(json.GetProperty("ended").GetBoolean());
        Assert.Equal(350m, json.GetProperty("currentPrice").GetDecimal());
        Assert.Equal(buyer2Id, json.GetProperty("winnerId").GetInt32());
        
        var bids = json.GetProperty("bids");
        Assert.Equal(2, bids.GetArrayLength());
        Assert.Equal(350m, bids[0].GetProperty("amount").GetDecimal());
        Assert.Equal(150m, bids[1].GetProperty("amount").GetDecimal());
    }

    [Fact]
    public async Task TM_AUC_02_OngoingAuctionWithBids_ReturnsHighestBidAsPriceWithoutWinner()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int auctionId = await Database.CreateAuctionAsync("Test game", DateTime.UtcNow.AddDays(1), sellerId);
        int buyer1Id = await Database.CreateUserAsync("buyer1@example.test", "Test1234!");
        int buyer2Id = await Database.CreateUserAsync("buyer2@example.test", "Test1234!");
        await Database.CreateBidAsync(auctionId, buyer1Id, 150m);
        await Database.CreateBidAsync(auctionId, buyer2Id, 350m);
        // When
        using var response = await client.GetAsync($"/api/auctions/{auctionId}");
        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(auctionId, json.GetProperty("id").GetInt32());
        Assert.False(json.GetProperty("ended").GetBoolean());
        Assert.Equal(350m, json.GetProperty("currentPrice").GetDecimal());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("winnerId").ValueKind);

        var bids = json.GetProperty("bids");
        Assert.Equal(2, bids.GetArrayLength());
        Assert.Equal(350m, bids[0].GetProperty("amount").GetDecimal());
        Assert.Equal(150m, bids[1].GetProperty("amount").GetDecimal());
    }

    [Fact]
    public async Task TM_AUC_08_EndedAuctionNoBids_ReturnAuctionWithoutPriceOrWinner()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int auctionId = await Database.CreateAuctionAsync("Test game", DateTime.UtcNow.AddDays(-1), sellerId);
        // When
        using var response = await client.GetAsync($"/api/auctions/{auctionId}");
        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(auctionId, json.GetProperty("id").GetInt32());
        Assert.True(json.GetProperty("ended").GetBoolean());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("currentPrice").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("winnerId").ValueKind);
        Assert.Equal(0, json.GetProperty("bids").GetArrayLength());
    }

    [Theory]
    [InlineData("TM-AUC-04", "999999")]
    [InlineData("TM-AUC-05", "0")]
    [InlineData("TM-AUC-06", "-1")]
    [InlineData("TM-AUC-07", "abc")]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM_ID is shown in the test results")]
    public async Task TM_AUC_04_07_InvalidOrMissingId_ReturnsNotFound(string testId, string auctionId)
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        // Auction doesn't exist here
        // When
        using var response = await client.GetAsync($"/api/auctions/{auctionId}");
        // Then
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task TM_AUC_33_ListAuctions_ReturnsAuctionsSortedById()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();

        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int auctionId1 = await Database.CreateAuctionAsync("Game Gears of War", DateTime.UtcNow.AddDays(1), sellerId);
        int auctionId2 = await Database.CreateAuctionAsync("Game Modern Warfare", DateTime.UtcNow.AddDays(1), sellerId);
        int auctionId3 = await Database.CreateAuctionAsync("Game Modern Warfare 4", DateTime.UtcNow.AddDays(1), sellerId);

        // When
        using var response = await client.GetAsync("/api/auctions");

        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<Auction>? auctions = await response.Content.ReadFromJsonAsync<List<Auction>>();
        Assert.NotNull(auctions);
        Assert.Equal(3, auctions.Count);
        Assert.Equal(auctionId1, auctions[0].Id);
        Assert.Equal(auctionId2, auctions[1].Id);
        Assert.Equal(auctionId3, auctions[2].Id);
    }

    [Fact]
    public async Task TM_AUC_41_ListAuctions_SortEndTime_ReturnsEndingSoonestFirst()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();

        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int endsLast = await Database.CreateAuctionAsync("Game Gears of War", DateTime.UtcNow.AddDays(3), sellerId);
        int endsFirst = await Database.CreateAuctionAsync("Game Modern Warfare", DateTime.UtcNow.AddDays(1), sellerId);
        int endsSecond = await Database.CreateAuctionAsync("Game Modern Warfare 4", DateTime.UtcNow.AddDays(2), sellerId);

        // When
        using var response = await client.GetAsync("/api/auctions?sort=endTime");

        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<Auction>? auctions = await response.Content.ReadFromJsonAsync<List<Auction>>();
        Assert.NotNull(auctions);
        Assert.Equal(3, auctions.Count);
        Assert.Equal(endsFirst, auctions[0].Id);
        Assert.Equal(endsSecond, auctions[1].Id);
        Assert.Equal(endsLast, auctions[2].Id);
    }

    [Fact]
    public async Task TM_AUC_42_ListAuctions_SortPrice_ReturnsLowestPriceFirstAndNoBidsLast()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();

        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int buyerId = await Database.CreateUserAsync("buyer@example.test", "Test1234!");
        int noBids = await Database.CreateAuctionAsync("Game Gears of War", DateTime.UtcNow.AddDays(1), sellerId);
        int highPrice = await Database.CreateAuctionAsync("Game Modern Warfare", DateTime.UtcNow.AddDays(1), sellerId);
        int lowPrice = await Database.CreateAuctionAsync("Game Modern Warfare 4", DateTime.UtcNow.AddDays(1), sellerId);
        await Database.CreateBidAsync(highPrice, buyerId, 100m);
        await Database.CreateBidAsync(highPrice, buyerId, 500m);
        await Database.CreateBidAsync(lowPrice, buyerId, 200m);

        // When
        using var response = await client.GetAsync("/api/auctions?sort=price");

        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<Auction>? auctions = await response.Content.ReadFromJsonAsync<List<Auction>>();
        Assert.NotNull(auctions);
        Assert.Equal(3, auctions.Count);
        Assert.Equal(lowPrice, auctions[0].Id);
        Assert.Equal(highPrice, auctions[1].Id);
        Assert.Equal(noBids, auctions[2].Id);
    }

    [Fact]
    public async Task TM_AUC_43_ListAuctions_StatusSold_ReturnsOnlySoldAuctions()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();

        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int ongoing = await Database.CreateAuctionAsync("Game Gears of War", DateTime.UtcNow.AddDays(1), sellerId);
        int sold = await Database.CreateAuctionAsync("Game Modern Warfare", DateTime.UtcNow.AddDays(1), sellerId);
        await Database.SetAuctionStatusAsync(sold, "Sold");

        // When
        using var response = await client.GetAsync("/api/auctions?status=Sold");

        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<Auction>? auctions = await response.Content.ReadFromJsonAsync<List<Auction>>();
        Assert.NotNull(auctions);
        Auction auction = Assert.Single(auctions);
        Assert.Equal(sold, auction.Id);
    }

    [Fact]
    public async Task TM_AUC_44_ListAuctions_NoStatus_ReturnsOnlyOngoingAuctions()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();

        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int ongoing = await Database.CreateAuctionAsync("Game Gears of War", DateTime.UtcNow.AddDays(1), sellerId);
        int sold = await Database.CreateAuctionAsync("Game Modern Warfare", DateTime.UtcNow.AddDays(1), sellerId);
        await Database.SetAuctionStatusAsync(sold, "Sold");

        // When
        using var response = await client.GetAsync("/api/auctions");

        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<Auction>? auctions = await response.Content.ReadFromJsonAsync<List<Auction>>();
        Assert.NotNull(auctions);
        Auction auction = Assert.Single(auctions);
        Assert.Equal(ongoing, auction.Id);
    }

    [Theory]
    [InlineData("Ended")]
    [InlineData("Cancelled")]
    public async Task TM_AUC_45_ListAuctions_StatusEndedOrCancelled_ReturnsOnlyThatStatus(string status)
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();

        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int ongoing = await Database.CreateAuctionAsync("Game Gears of War", DateTime.UtcNow.AddDays(1), sellerId);
        int other = await Database.CreateAuctionAsync("Game Modern Warfare", DateTime.UtcNow.AddDays(1), sellerId);
        await Database.SetAuctionStatusAsync(other, status);

        // When
        using var response = await client.GetAsync($"/api/auctions?status={status}");

        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<Auction>? auctions = await response.Content.ReadFromJsonAsync<List<Auction>>();
        Assert.NotNull(auctions);
        Auction auction = Assert.Single(auctions);
        Assert.Equal(other, auction.Id);
    }

    [Fact]
    public async Task TM_AUC_46_ListAuctions_PlatformId_ReturnsOnlyThatPlatform()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();

        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int playStation2 = await Database.CreateAuctionAsync("Game Gears of War", DateTime.UtcNow.AddDays(1), sellerId);
        int gameBoy = await Database.CreateAuctionAsync("Game Tetris", DateTime.UtcNow.AddDays(1), sellerId);
        await Database.SetAuctionPlatformAsync(gameBoy, 4);

        // When
        using var response = await client.GetAsync("/api/auctions?platformId=4");

        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<Auction>? auctions = await response.Content.ReadFromJsonAsync<List<Auction>>();
        Assert.NotNull(auctions);
        Auction auction = Assert.Single(auctions);
        Assert.Equal(gameBoy, auction.Id);
    }

    [Fact]
    public async Task TM_AUC_47_ListAuctions_StatusPlatformAndSort_WorkTogether()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();

        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        int buyerId = await Database.CreateUserAsync("buyer@example.test", "Test1234!");
        int expensive = await Database.CreateAuctionAsync("Game Zelda", DateTime.UtcNow.AddDays(1), sellerId);
        int cheap = await Database.CreateAuctionAsync("Game Tetris", DateTime.UtcNow.AddDays(1), sellerId);
        int ongoing = await Database.CreateAuctionAsync("Game Super Mario", DateTime.UtcNow.AddDays(1), sellerId);
        int playStation2 = await Database.CreateAuctionAsync("Game Gears of War", DateTime.UtcNow.AddDays(1), sellerId);

        // Three auctions are for Game Boy
        await Database.SetAuctionPlatformAsync(expensive, 4);
        await Database.SetAuctionPlatformAsync(cheap, 4);
        await Database.SetAuctionPlatformAsync(ongoing, 4);

        await Database.CreateBidAsync(expensive, buyerId, 200m);
        await Database.CreateBidAsync(cheap, buyerId, 100m);

        // Three auctions are sold
        await Database.SetAuctionStatusAsync(expensive, "Sold");
        await Database.SetAuctionStatusAsync(cheap, "Sold");
        await Database.SetAuctionStatusAsync(playStation2, "Sold");

        // When
        using var response = await client.GetAsync("/api/auctions?status=Sold&platformId=4&sort=price");

        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<Auction>? auctions = await response.Content.ReadFromJsonAsync<List<Auction>>();
        Assert.NotNull(auctions);
        Assert.Equal(2, auctions.Count);
        Assert.Equal(cheap, auctions[0].Id);
        Assert.Equal(expensive, auctions[1].Id);
    }

    [Fact]
    public async Task TM_AUC_19_PostAuction_EndTimeWithoutTimezone_IsTreatedAsUtc()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();

        // Given
        var email = "seller@example.test";
        var password = "Test1234!";
        await Database.CreateUserAsync(email, password);
        var platformId = await Database.GetPlatformIdAsync();
        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
        // Guard: checking that login succeeded
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        // When
        var endTime = DateTime.UtcNow.Date.AddDays(2).AddHours(12);
        using var response = await client.PostAsJsonAsync("/api/auctions",
        new { platformId,  name = "An old synth", endTime = endTime.ToString("yyyy-MM-ddTHH:mm:ss") });

        // Then
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Auction? auction = await response.Content.ReadFromJsonAsync<Auction>();
        Assert.NotNull(auction);
        Assert.Equal(new DateTimeOffset(endTime, TimeSpan.Zero), auction.EndTime);
    }

    [Fact]
    public async Task TM_AUC_53_GetAuctionById_ReturnsDescription()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();
        // Given
        int sellerId = await Database.CreateUserAsync("seller@example.test", "Test1234!");
        string description = "This is some description";
        int auctionId = await Database.CreateAuctionAsync("Test game", DateTime.UtcNow.AddDays(1), sellerId, description);
        // When
        using var response = await client.GetAsync($"/api/auctions/{auctionId}");
        // Then
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(auctionId, json.GetProperty("id").GetInt32());
        Assert.Equal(description, json.GetProperty("description").GetString());
    }

    
    [Fact]
    public async Task TM_AUC_58_PostAuction_WithStartAmount_SavesItInDatabase()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();

        // Given
        var email = "seller@example.test";
        var password = "Test1234!";
        await Database.CreateUserAsync(email, password);
        var platformId = await Database.GetPlatformIdAsync();
        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
        // Guard: checking that login succeeded
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        // When
        using var response = await client.PostAsJsonAsync("/api/auctions",
        new { platformId, name = "Old guitar", endTime = DateTimeOffset.UtcNow.AddDays(1), startAmount = 100 });

        // Then
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Auction? auction = await response.Content.ReadFromJsonAsync<Auction>();
        Assert.NotNull(auction);
        Assert.Equal(100m, await Database.GetStartAmountAsync(auction.Id));
    }

    [Fact]
    public async Task TM_AUC_59_PostAuction_WithoutStartAmount_SavesOne()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();

        // Given
        var email = "seller@example.test";
        var password = "Test1234!";
        await Database.CreateUserAsync(email, password);
        var platformId = await Database.GetPlatformIdAsync();
        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
        // Guard: checking that login succeeded
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        // When
        using var response = await client.PostAsJsonAsync("/api/auctions",
        new { platformId, name = "Old guitar", endTime = DateTimeOffset.UtcNow.AddDays(1) });

        // Then
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Auction? auction = await response.Content.ReadFromJsonAsync<Auction>();
        Assert.NotNull(auction);
        Assert.Equal(1m, await Database.GetStartAmountAsync(auction.Id));
    }

    [Fact]
    public async Task TM_AUC_69_PostAuction_WithBuyNowAmount_SavesItInDatabase()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();

        // Given
        var email = "seller@example.test";
        var password = "Test1234!";
        await Database.CreateUserAsync(email, password);
        var platformId = await Database.GetPlatformIdAsync();
        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
        // Guard: checking that login succeeded
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        // When
        using var response = await client.PostAsJsonAsync("/api/auctions",
        new { platformId, name = "Old guitar", endTime = DateTimeOffset.UtcNow.AddDays(1), startAmount = 100, buyNowAmount = 300 });

        // Then
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Auction? auction = await response.Content.ReadFromJsonAsync<Auction>();
        Assert.NotNull(auction);
        Assert.Equal(300m, await Database.GetBuyNowAmountAsync(auction.Id));
    }

    [Fact]
    public async Task TM_AUC_70_PostAuction_WithoutBuyNowAmount_SavesNull()
    {
        // Setup
        using var factory = new ApiFactory(Database);
        using var client = factory.CreateClient();

        // Given
        var email = "seller@example.test";
        var password = "Test1234!";
        await Database.CreateUserAsync(email, password);
        var platformId = await Database.GetPlatformIdAsync();
        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, password));
        // Guard: checking that login succeeded
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        // When
        using var response = await client.PostAsJsonAsync("/api/auctions",
        new { platformId, name = "Old guitar", endTime = DateTimeOffset.UtcNow.AddDays(1), startAmount = 100 });

        // Then
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Auction? auction = await response.Content.ReadFromJsonAsync<Auction>();
        Assert.NotNull(auction);
        Assert.Null(await Database.GetBuyNowAmountAsync(auction.Id));
    }
}



