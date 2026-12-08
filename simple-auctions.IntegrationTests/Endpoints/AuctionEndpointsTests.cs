using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using SimpleAuctions.DTOs;
using SimpleAuctions.IntegrationTests.Infrastructure;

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
        int auctionId = await Database.CreateAuctionAsync("Testspel", DateTime.UtcNow.AddDays(1), sellerId);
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
        int auctionId = await Database.CreateAuctionAsync("Testspel", DateTime.UtcNow.AddDays(-1), sellerId);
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
        int auctionId = await Database.CreateAuctionAsync("Testspel", DateTime.UtcNow.AddDays(1), sellerId);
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
        int auctionId = await Database.CreateAuctionAsync("Testspel", DateTime.UtcNow.AddDays(-1), sellerId);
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
}