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
    [Fact]
    public async Task TM_MYAUC_02_LoggedIn_ReturnsOkWithOwnAuctions()
    {
        // Given: användare 2 är inloggad och är säljare av två auktioner
        var repository = Substitute.For<IAuctionRepository>();
        var auctions = new List<Auction>
        {
            new(1, "Pågående auktion", DateTimeOffset.UtcNow.AddDays(1), 2),
            new(2, "Avslutad auktion", DateTimeOffset.UtcNow.AddDays(-1), 2)
        };
        repository.GetBySeller(2).Returns(auctions); // auktioner där anv. 2 är säljare

        // Låtsas-session där "UserId" är 2 (4 bytes, samma som i MyBidAuctionsTests)
        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] { 0, 0, 0, 2 }; return true; });
        var context = new DefaultHttpContext();
        context.Session = session;

        // When
        var result = await AuctionEndpoints.GetMyAuctionsAsync(context, repository);

        // Then: 200 och exakt listan från repositoryt
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);
        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        Assert.Same(auctions, valueResult.Value);
    }
}