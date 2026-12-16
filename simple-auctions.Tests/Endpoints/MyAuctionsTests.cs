using Microsoft.AspNetCore.Http;
using NSubstitute;
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests.Endpoints;

public class MyAuctionsTests
{
    [Fact]
    public async Task TM_MYAUC_01_NotLoggedIn_ReturnsUnauthorized()
    {
        // Given: empty fake session = not logged in
        var repository = Substitute.For<IAuctionRepository>();
        var context = new DefaultHttpContext();
        context.Session = Substitute.For<ISession>();

        // When
        var result = await AuctionEndpoints.GetMyAuctionsAsync(context, repository);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
        // The database must not be queried when not logged in (guards against the code being reordered later)
        await repository.DidNotReceive().GetBySeller(Arg.Any<int>());
    }

    [Fact]
    public async Task TM_MYAUC_02_LoggedIn_ReturnsOkWithOwnAuctions()
    {
        // Given: user 2 is logged in and is the seller of two auctions
        var repository = Substitute.For<IAuctionRepository>();
        var auctions = new List<MyAuctionDto>
        {
            new(1, 2, "Not started", DateTimeOffset.UtcNow.AddDays(1), 0, null, "Ongoing", "Small scratches test.", null),   // no bids
            new(2, 3, "Ended", DateTimeOffset.UtcNow.AddDays(-1), 2, 250m, "Ended", "Small scratches test.", 1000.50m)       // 2 bids, highest 250
        };
        repository.GetBySeller(2).Returns(auctions); // auctions where user 2 is the seller

        // Fake session where "UserId" is 2 (4 bytes, same as in MyBidAuctionsTests)
        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] { 0, 0, 0, 2 }; return true; });
        var context = new DefaultHttpContext();
        context.Session = session;

        // When
        var result = await AuctionEndpoints.GetMyAuctionsAsync(context, repository);

        // Then: 200 and exactly the list from the repository
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);
        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        Assert.Same(auctions, valueResult.Value);

        // Then: every field of both auctions is returned, including platform, description and buy now
        var returned = Assert.IsAssignableFrom<List<MyAuctionDto>>(valueResult.Value);
        Assert.Equal(2, returned.Count);

        var notStarted = returned[0];
        Assert.Equal(1, notStarted.Id);
        Assert.Equal(2, notStarted.PlatformId);
        Assert.Equal("Not started", notStarted.Name);
        Assert.Equal(auctions[0].EndTime, notStarted.EndTime);
        Assert.Equal(0, notStarted.BidCount);
        Assert.Null(notStarted.CurrentPrice);
        Assert.Equal("Ongoing", notStarted.Status);
        Assert.Equal("Small scratches test.", notStarted.Description);
        Assert.Null(notStarted.BuyNow);

        var ended = returned[1];
        Assert.Equal(2, ended.Id);
        Assert.Equal(3, ended.PlatformId);
        Assert.Equal("Ended", ended.Name);
        Assert.Equal(auctions[1].EndTime, ended.EndTime);
        Assert.Equal(2, ended.BidCount);
        Assert.Equal(250m, ended.CurrentPrice);
        Assert.Equal("Ended", ended.Status);
        Assert.Equal("Small scratches test.", ended.Description);
        Assert.Equal(1000.50m, ended.BuyNow);
    }
}