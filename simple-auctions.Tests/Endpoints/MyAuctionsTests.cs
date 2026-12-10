using Microsoft.AspNetCore.Http;
using NSubstitute;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Repositories;
using SimpleAuctions.Models;

namespace SimpleAuctions.Tests.Endpoints;

public class MyAuctionsTests
{
    [Fact]
    public async Task TM_MYAUC_01_NotLoggedIn_ReturnsUnauthorized()
    {
        // Given: tom låtsas-session = inte inloggad
        var repository = Substitute.For<IAuctionRepository>();
        var context = new DefaultHttpContext();
        context.Session = Substitute.For<ISession>();

        // When
        var result = await AuctionEndpoints.GetMyAuctionsAsync(context, repository);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
        // Databasen ska inte frågas om man inte är inloggad (skydd om koden flyttas om senare)
        await repository.DidNotReceive().GetBySeller(Arg.Any<int>());
    }
}