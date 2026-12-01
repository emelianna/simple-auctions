using Microsoft.AspNetCore.Http;
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using NSubstitute;
using Xunit;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using System.Text.Json;

namespace SimpleAuctions.Tests.UnitTests.Endpoints;
public class GetActionByIdTest
{
    //User(int Id, string Email, string PasswordHash);
    //Auction(int Id, string Name, DateTimeOffset EndTime, int SellerId);
    //Bid(int Id, decimal Amount, DateTimeOffset Time, int BuyerId, int AuctionId);
    //DateTimeOffset format: new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero)

    
    [Fact]
    public async Task GetAuctionById_ReturnsOk_WhenAuctionExist()
    {
        //Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var auction = new Auction(1, "TestObj num1", new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero), 1);
        var bids = new List<Bid>
            {new (1, 200m,new DateTimeOffset(2026, 12, 13, 13, 0, 0, TimeSpan.Zero), 2, 1 ),};

        auctionRepo.GetById(1).Returns(auction);
        bidRepo.GetByAuction(1).Returns(bids);
        //When
        IResult result = await AuctionEndpoints.GetActionByIdAsync(1, auctionRepo, bidRepo);
        //Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);

        var valueResult = Assert.IsAssignableFrom<IValueHttpResult> (result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);

        Assert.Equal(1, json.GetProperty("Id").GetInt32());
        Assert.Equal("TestObj num1", json.GetProperty("Name").GetString());
        Assert.False(json.GetProperty("ended").GetBoolean());
        Assert.Equal(200m, json.GetProperty("currentPrice").GetDecimal());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("winnerId").ValueKind);
        Assert.Equal(1, json.GetProperty("bids").GetArrayLength());
    }
}
