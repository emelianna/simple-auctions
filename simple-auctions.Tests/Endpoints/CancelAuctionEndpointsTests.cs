using Microsoft.AspNetCore.Http;
using NSubstitute;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests.Endpoints;

public class CancelAuctionEndpointsTests
{
    [Fact]
    public async Task TM_ADM_01_NotLoggedIn_ReturnsUnauthorized()
    {
        // Setup
        var auctions = Substitute.For<IAuctionRepository>();
        var users = Substitute.For<IUserRepository>();
        var context = new DefaultHttpContext();
        context.Session = Substitute.For<ISession>();

        // When
        var result = await AuctionEndpoints.CancelAuctionAsync(1, context, auctions, users);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(401, statusResult.StatusCode);
        await auctions.DidNotReceive().Cancel(Arg.Any<int>());
    }
}