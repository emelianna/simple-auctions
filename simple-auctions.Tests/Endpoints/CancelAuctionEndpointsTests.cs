using System.Text.Json;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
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

    [Fact]
    public async Task TM_ADM_02_LoggedInNotAdmin_ReturnsForbidden()
    {
        // Setup
        var auctions = Substitute.For<IAuctionRepository>();
        var users = Substitute.For<IUserRepository>();
        var context = new DefaultHttpContext();
        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] { 0, 0, 0, 1 }; return true; });
        context.Session = session;

        // Given
        users.IsAdmin(1).Returns(false);

        // When
        var result = await AuctionEndpoints.CancelAuctionAsync(1, context, auctions, users);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(403, statusResult.StatusCode);
        await auctions.DidNotReceive().Cancel(Arg.Any<int>());
        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);
        Assert.Equal("Only admins can cancel auctions.", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task TM_ADM_05_AuctionNotFound_ReturnsNotFound()
    {
        // Setup
        var auctions = Substitute.For<IAuctionRepository>();
        var users = Substitute.For<IUserRepository>();
        var context = new DefaultHttpContext();
        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] { 0, 0, 0, 1 }; return true; });
        context.Session = session;

        // Given
        users.IsAdmin(1).Returns(true);
        auctions.GetById(999999).Returns((Auction?)null);

        // When
        var result = await AuctionEndpoints.CancelAuctionAsync(999999, context, auctions, users);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(404, statusResult.StatusCode);
        await auctions.DidNotReceive().Cancel(Arg.Any<int>());
    }

    [Fact]
    public async Task TM_ADM_06_AuctionNotOngoing_ReturnsBadRequest()
    {
        // Setup
        var auctions = Substitute.For<IAuctionRepository>();
        var users = Substitute.For<IUserRepository>();
        var context = new DefaultHttpContext();
        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] { 0, 0, 0, 1 }; return true; });
        context.Session = session;

        // Given
        users.IsAdmin(1).Returns(true);
        auctions.GetById(1).Returns(new Auction(1, "Gammal synt", DateTimeOffset.UtcNow.AddDays(1), 2));
        auctions.Cancel(1).Returns(false);

        // When
        var result = await AuctionEndpoints.CancelAuctionAsync(1, context, auctions, users);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(400, statusResult.StatusCode);
    }

    [Fact]
    public async Task TM_ADM_04_AdminCancelsOngoingAuction_ReturnsOk()
    {
        // Setup
        var auctions = Substitute.For<IAuctionRepository>();
        var users = Substitute.For<IUserRepository>();
        var context = new DefaultHttpContext();
        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] { 0, 0, 0, 1 }; return true; });
        context.Session = session;

        // Given
        users.IsAdmin(1).Returns(true);
        auctions.GetById(1).Returns(new Auction(1, "Gammal synt", DateTimeOffset.UtcNow.AddDays(1), 2));
        auctions.Cancel(1).Returns(true);

        // When
        var result = await AuctionEndpoints.CancelAuctionAsync(1, context, auctions, users);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(200, statusResult.StatusCode);
        await auctions.Received(1).Cancel(1);
    }
}