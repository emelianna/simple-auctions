using Microsoft.AspNetCore.Http;
using NSubstitute;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Repositories;
using SimpleAuctions.Models;
using SimpleAuctions.DTOs;
namespace SimpleAuctions.Tests.Endpoints;

public class BidEndpointsTests
{
    [Theory]
    [InlineData(999)]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task TM_BID_01_AuctionDoesNotExist_ReturnsNotFound(int id)
    {
        // Setup
        var auctions = Substitute.For<IAuctionRepository>();
        var bids = Substitute.For<IBidRepository>();

        // When
        var result = await BidEndpoints.GetBidsAsync(id, auctions, bids);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(404, statusResult.StatusCode);
        await bids.DidNotReceive().GetByAuction(Arg.Any<int>());
    }

    [Fact]
    public async Task AuctionExists_ReturnsOkWithBids()
    {
        // Setup
        var auctions = Substitute.For<IAuctionRepository>();
        var bids = Substitute.For<IBidRepository>();
        var expectedBids = new List<Bid>
        {
            new Bid(2, 200m, DateTimeOffset.UtcNow, 5, 1),
            new Bid(1, 100m, DateTimeOffset.UtcNow, 4, 1)
        };
        auctions.GetById(1).Returns(new Auction(1, "Test", DateTimeOffset.UtcNow.AddDays(1), 3));
        bids.GetByAuction(1).Returns(expectedBids);

        // When
        var result = await BidEndpoints.GetBidsAsync(1, auctions, bids);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(200, statusResult.StatusCode);
        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        Assert.Equal(expectedBids, valueResult.Value);
    }
    
    [Fact]
    public async Task TM_BID_13_NotLoggedIn_ReturnsUnauthorized()
    {
        // Setup
        var repository = Substitute.For<IBidRepository>();
        var context = new DefaultHttpContext();
        context.Session = Substitute.For<ISession>();

        // When
        var result = await BidEndpoints.CreateBidAsync(1, new CreateBidDto(100m), context, repository);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(401, statusResult.StatusCode);
        await repository.DidNotReceive().Create(Arg.Any<int>(), Arg.Any<decimal>(), Arg.Any<int>());
    }

    [Fact]
    public async Task TM_BID_10_AuctionDoesNotExist_ReturnsNotFound()
    {
        // Setup
        var repository = Substitute.For<IBidRepository>();
        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] { 0, 0, 0, 2 }; return true; });
        var context = new DefaultHttpContext();
        context.Session = session;
        repository.Create(999, 100m, 2).Returns((null, null, false));

        // When
        var result = await BidEndpoints.CreateBidAsync(999, new CreateBidDto(100m), context, repository);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(404, statusResult.StatusCode);
    }

    [Fact]
    public async Task TM_BID_06_BidTooLow_ReturnsBadRequest()
    {
        //Setup 
        var repository = Substitute.For<IBidRepository>();
        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte [] { 0,0,0,2 }; return true; });
        var context = new DefaultHttpContext();
        context.Session = session;
        repository.Create(1, 50m, 2).Returns((null, "Bid too low", true));
        
        // When 
        var result = await BidEndpoints.CreateBidAsync(1, new CreateBidDto(50m), context, repository);

        // Then 
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(400, statusResult.StatusCode);
    }
    
    [Fact]
    public async Task ValidBid_ReturnsCreatedWithBid()
    {
        // Setup
        var repository = Substitute.For<IBidRepository>();
        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] { 0, 0, 0, 2 }; return true; });
        var context = new DefaultHttpContext();
        context.Session = session;
        var expectedBid = new Bid(1, 150m, DateTimeOffset.UtcNow, 2, 1);
        repository.Create(1, 150m, 2).Returns((expectedBid, null, true));

        // When
        var result = await BidEndpoints.CreateBidAsync(1, new CreateBidDto(150m), context, repository);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(201, statusResult.StatusCode);
        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        Assert.Equal(expectedBid, valueResult.Value);
    }
}