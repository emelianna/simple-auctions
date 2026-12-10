using Microsoft.AspNetCore.Http;
using NSubstitute;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Repositories;
using SimpleAuctions.Models;

namespace SimpleAuctions.Tests.Endpoints;

public class MyBidAuctionsTests
{
    [Fact]
    public async Task TM_MYBID_01_NotLoggedIn_ReturnsUnauthorized()
    {
        // Given: a fake repository and no UserId = not logged in
        var repository = Substitute.For<IAuctionRepository>();
        var context = new DefaultHttpContext();
        context.Session = Substitute.For<ISession>(); // empty fake session

        // When
        var result = await AuctionEndpoints.GetMyBidAuctionsAsync(context, repository);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
        // The database must not be queried when not logged in (guards against the code being reordered later)
        await repository.DidNotReceive().GetByBidder(Arg.Any<int>());
    }
    [Fact]
    public async Task TM_MYBID_02_LoggedIn_ReturnsOkWithAuctionsUserBidOn()
    {
        // Given: user 2 is logged in and has bid on two auctions
        var repository = Substitute.For<IAuctionRepository>();
        var auctions = new List<Auction>
        {
            new(1, "Pågående auktion", DateTimeOffset.UtcNow.AddDays(1), 5),
            new(2, "Avslutad auktion", DateTimeOffset.UtcNow.AddDays(-1), 6)
        };
        
        repository.GetByBidder(2).Returns(auctions); // auctions user 2 has bid on

        // Fake session: the endpoint reads UserId via GetInt32,
        // which calls TryGetValue behind the scenes
        var session = Substitute.For<ISession>();
        // When "UserId" is requested: put the number 2 in the out parameter (x[1])
        // as 4 bytes, and return true (= the value exists)
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] { 0, 0, 0, 2 }; return true; });

        // Empty request with our session attached = user 2 is logged in
        var context = new DefaultHttpContext();
        context.Session = session;

        // When
        var result = await AuctionEndpoints.GetMyBidAuctionsAsync(context, repository);

        // Then: 200 and exactly the list from the repository
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);
        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        Assert.Same(auctions, valueResult.Value);
    }
}