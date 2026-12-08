using Microsoft.AspNetCore.Http;
using NSubstitute;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests.Endpoints;

public class MyBidAuctionsTests
{
    [Fact]
    public async Task TM_MYBID_01_NotLoggedIn_ReturnsUnauthorized()
    {
        // Given: ett låtsas-repository utan UserId skapas = inte inloggad
        var repository = Substitute.For<IAuctionRepository>();
        var context = new DefaultHttpContext();
        context.Session = Substitute.For<ISession>(); //tom låtsas-session

        // When
        var result = await AuctionEndpoints.GetMyBidAuctionsAsync(context, repository);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
    }
}