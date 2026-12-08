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
}