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
        // Given: ett låtsas-repository utan UserId skapas = inte inloggad
        var repository = Substitute.For<IAuctionRepository>();
        var context = new DefaultHttpContext();
        context.Session = Substitute.For<ISession>(); //tom låtsas-session

        // When
        var result = await AuctionEndpoints.GetMyBidAuctionsAsync(context, repository);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
        // Databasen ska inte frågas om man inte är inloggad (skydd om koden flyttas om senare)
        await repository.DidNotReceive().GetByBidder(Arg.Any<int>());
    }
    [Fact]
    public async Task TM_MYBID_02_LoggedIn_ReturnsOkWithAuctionsUserBidOn()
    {
        // Given: användare 2 är inloggad och har budat på två auktioner
        var repository = Substitute.For<IAuctionRepository>();
        var auctions = new List<Auction>
        {
            new(1, "Pågående auktion", DateTimeOffset.UtcNow.AddDays(1), 5),
            new(2, "Avslutad auktion", DateTimeOffset.UtcNow.AddDays(-1), 6)
        };
        
        repository.GetByBidder(2).Returns(auctions); //auktioner som anv. 2 budat på

        // Låtsassession: endpointen läser UserId via GetInt32,
        // som i bakgrunden anropar TryGetValue
        var session = Substitute.For<ISession>();
        // När "UserId" efterfrågas: lägg talet 2 i out-parametern (x[1])
        // som 4 bytes, och svara true (= värdet finns)
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] { 0, 0, 0, 2 }; return true; });

        // Tomt anrop med vår session inkopplad = användare 2 är inloggad
        var context = new DefaultHttpContext();
        context.Session = session;

        // When
        var result = await AuctionEndpoints.GetMyBidAuctionsAsync(context, repository);

        // Then: 200 och exakt listan från repositoryt
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);
        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        Assert.Same(auctions, valueResult.Value);
    }
}