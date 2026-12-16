using Microsoft.AspNetCore.Http;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using NSubstitute;
using System.Text.Json;
using System.Diagnostics.CodeAnalysis;
using SimpleAuctions.DTOs;

namespace SimpleAuctions.Tests.Endpoints;
public class AuctionEndpointsTests
{
    [Fact]  //TM-AUC-01
    public async Task GetAuctionById_ReturnsEndedWithWinnerWithExistBids()
    {
        //Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var auction = new Auction(3, "Oil painting", DateTimeOffset.UtcNow.AddHours(-1), 1);
        var bids = new List<Bid>
        {
            new(2, 320m, DateTimeOffset.UtcNow.AddHours(-2), 4, 3),
            new(1, 300m, DateTimeOffset.UtcNow.AddHours(-3), 5, 3)
        };

        auctionRepo.GetById(3).Returns(auction);
        bidRepo.GetByAuction(3).Returns(bids);
        //When
        IResult result = await AuctionEndpoints.GetAuctionByIdAsync(3, auctionRepo, bidRepo);
        //Then 
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);

        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);

        Assert.True(json.GetProperty("ended").GetBoolean());
        Assert.Equal(320m, json.GetProperty("currentPrice").GetDecimal());
        Assert.Equal(4, json.GetProperty("winnerId").GetInt32());
        Assert.Equal(2, json.GetProperty("bids").GetArrayLength());
    }

    [Fact] //TM-AUC-02
    public async Task GetAuctionById_ReturnsOk_WhenAuctionExist()
    {
        //Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var auction = new Auction(1, "TestObj num1", DateTimeOffset.UtcNow.AddDays(1), 1);
        var bids = new List<Bid>
            {new (1, 200m, DateTimeOffset.UtcNow.AddHours(-1), 2, 1 ),};

        auctionRepo.GetById(1).Returns(auction);
        bidRepo.GetByAuction(1).Returns(bids);
        //When
        IResult result = await AuctionEndpoints.GetAuctionByIdAsync(1, auctionRepo, bidRepo);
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

    [Fact] //TM-AUC-03
    public async Task GetAuctionById_ReturnsNullPriceAndNoWinner_WhenActiveAuctionNoBids()
    {
        //Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var auction = new Auction(6, "SteamController v2", DateTimeOffset.UtcNow.AddDays(1), 2);
        var bids = new List<Bid>();

        auctionRepo.GetById(6).Returns(auction);
        bidRepo.GetByAuction(6).Returns(bids);
        //When 
        IResult result = await AuctionEndpoints.GetAuctionByIdAsync(6, auctionRepo, bidRepo);
        //Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);

        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);

        Assert.False(json.GetProperty("ended").GetBoolean());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("currentPrice").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("winnerId").ValueKind);
        Assert.Equal(0, json.GetProperty("bids").GetArrayLength());

    }

    [Theory]
    [InlineData("TM-AUC-04", 7)] 
    [InlineData("TM-AUC-05",0)]  
    [InlineData("TM-AUC-06", -1)] 
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
    public async Task GetAuctionById_ReturnsNotFound_WhenAuctionDoesNotExist(string tmId , int invalidId)
    {
        //Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var auction = new Auction(1, "SteamController v2", DateTimeOffset.UtcNow.AddDays(1), 2);
        var bids = new List<Bid>();

        auctionRepo.GetById(1).Returns(auction);
        bidRepo.GetByAuction(1).Returns(bids);
        //When
        IResult result = await AuctionEndpoints.GetAuctionByIdAsync(invalidId, auctionRepo, bidRepo);
        //Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, statusResult.StatusCode);
        await bidRepo.DidNotReceive().GetByAuction(Arg.Any<int>());
    }

    [Fact] //TM-AUC-08
    public async Task GetAuctionById_ReturnsEndedWithNoWinner_WhenEndedAuctionHasNoBids()
    {
        //Given
        var auctionRepo =  Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var auction = new Auction(8, "Unsold object", DateTimeOffset.UtcNow.AddHours(-1), 2);
        var bids = new List<Bid>();

        auctionRepo.GetById(8).Returns(auction);
        bidRepo.GetByAuction(8).Returns(bids);
        //When
        IResult result = await AuctionEndpoints.GetAuctionByIdAsync(8, auctionRepo, bidRepo);
        //Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);

        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);

        Assert.True(json.GetProperty("ended").GetBoolean());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("currentPrice").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("winnerId").ValueKind);
        Assert.Equal(0, json.GetProperty("bids").GetArrayLength());
    }

    [Fact] //TM-AUC-30
    public async Task GetAllAuctions_ReturnsOk_WithAuctions()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var auctions = new List<Auction>
        {
            new(5, "Game Gears of War", DateTimeOffset.UtcNow.AddDays(1), 1),
            new(2, "Game Modern Warfare", DateTimeOffset.UtcNow.AddDays(1), 2),
            new(1, "Game Modern Warfare 4", DateTimeOffset.UtcNow.AddDays(1), 4)
        };

        auctionRepo.GetAll().Returns(auctions);

        // When
        IResult result = await AuctionEndpoints.GetAllAuctionsAsync(auctionRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);

        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);

        Assert.Equal(3, json.GetArrayLength());
    }

    [Fact] //TM-AUC-35
    public async Task GetAllAuctions_ReturnsOk_WithEndedAuction()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var auctions = new List<Auction>
        {
            new(12, "Ended test auction", new DateTimeOffset(2020, 1, 1, 12, 0, 0, TimeSpan.Zero), 1)
        };

        auctionRepo.GetAll().Returns(auctions);

        // When
        IResult result = await AuctionEndpoints.GetAllAuctionsAsync(auctionRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, statusResult.StatusCode);

        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);

        Assert.Equal(1, json.GetArrayLength());
    }

    [Fact] //TM-AUC-09
    public async Task CreateAuction_ReturnsUnauthorized_WhenNotLoggedIn()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        context.Session = session;

        var data = new CreateAuctionDto(1, "An old synth", DateTimeOffset.UtcNow.AddDays(1));

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusResult.StatusCode);
        await auctionRepo.DidNotReceive().Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>());
    } 

    [Fact] //TM-AUC-10, TM-AUC-22
    public async Task CreateAuction_ReturnsCreated_WhenLoggedIn()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;
        
        var data = new CreateAuctionDto(1, "An old synth", DateTimeOffset.UtcNow.AddDays(1));

        auctionRepo.Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>()).Returns(new Auction(1, "An old synth", data.EndTime, 1));
        
        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, statusResult.StatusCode);

        await auctionRepo.Received(1).Create(1,"An old synth", data.EndTime, 1);

    }

    [Theory]
    [InlineData("TM-AUC-11", "")]
    [InlineData("TM-AUC-12", "   ")]
    [InlineData("TM-AUC-13", null)]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
    public async Task CreateAuction_ReturnsBadRequest_WhenNameIsInvalid(string tmId, string? name)
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;

        var data = new CreateAuctionDto(1, name!, DateTimeOffset.UtcNow.AddDays(1));

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
        await auctionRepo.DidNotReceive().Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>());
    }

    [Theory]
    [InlineData("TM-AUC-17", "Old guitar", 2020)]
    [InlineData("TM-AUC-21", "Old guitar", 1)]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
    public async Task CreateAuction_ReturnsBadRequest_WhenEndTimeIsInvalid(string tmId, string? name, int endYear)
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;

        var data = new CreateAuctionDto(1, name!, new DateTimeOffset(endYear, 1, 1, 12, 0, 0, TimeSpan.Zero));

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
        await auctionRepo.DidNotReceive().Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>());
    }

    [Fact] //TM-AUC-16
    public async Task CreateAuction_TrimsName_BeforeSaving()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;
        
        var data = new CreateAuctionDto(1, " Old guitar ", DateTimeOffset.UtcNow.AddDays(1));

        auctionRepo.Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>()).Returns(new Auction(1, "Old guitar", data.EndTime, 1));

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, statusResult.StatusCode);

        await auctionRepo.Received(1).Create(1,"Old guitar", data.EndTime, 1);

    } 

    [Fact] //TM-AUC-14
    public async Task CreateAuction_ReturnsCreated_WhenNameIs200Chars()
    {
        // Given
        var name200 = string.Concat(Enumerable.Repeat("0123456789", 20));
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;
        
        var data = new CreateAuctionDto(1, name200, DateTimeOffset.UtcNow.AddDays(1));

        auctionRepo.Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>()).Returns(new Auction(1, name200, data.EndTime, 1));

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, statusResult.StatusCode);

        await auctionRepo.Received(1).Create(1, name200, data.EndTime, 1);

    }

    [Fact] //TM-AUC-15
    public async Task CreateAuction_ReturnsBadRequest_WhenNameIs201Chars()
    {
        // Given
        var name201 = string.Concat(Enumerable.Repeat("0123456789", 20)) + "0";
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;
        
        var data = new CreateAuctionDto(1, name201, DateTimeOffset.UtcNow.AddDays(1));

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);

        await auctionRepo.DidNotReceive().Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>());
    }

    [Theory]
    [InlineData("TM-PLAT-03", 0)]
    [InlineData("TM-PLAT-03", -2)]
    [SuppressMessage("Usage", "xUnit1026", Justification = "TM id is shown in the test output")]
    public async Task CreateAuction_ReturnsBadRequest_WhenPlatformIdIsZeroOrNegative(string tmId, int platformId)
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;

        var data = new CreateAuctionDto(platformId, "Test item", DateTimeOffset.UtcNow.AddDays(1));

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
        await auctionRepo.DidNotReceive().Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>());
    }

    [Fact] //TM-AUC-39, max 7 days rule
    public async Task CreateAuction_ReturnsBadRequest_WhenEndTimeIsMoreThan7Days()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;

        var endTime = DateTimeOffset.UtcNow.AddDays(7).AddMinutes(1);
        var data = new CreateAuctionDto(1, "An old synth", endTime);

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);

        await auctionRepo.DidNotReceive().Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>());
    }

    [Fact] //TM-AUC-40, max 7 days rule
    public async Task CreateAuction_ReturnsCreated_WhenEndTimeIsExactly7Days()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;

        var data = new CreateAuctionDto(1, "An old synth", DateTimeOffset.UtcNow.AddDays(7));

        auctionRepo.Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>()).Returns(new Auction(1, "An old synth", data.EndTime, 1));

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, statusResult.StatusCode);

        await auctionRepo.Received(1).Create(1, "An old synth", data.EndTime, 1);
    }
    
    [Fact]
    public async Task TM_PLAT_04_CreateAuction_ReturnsBadRequest_WhenPlatformIdNotExist()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(999).Returns(false);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;
        var platformId = 999;
        var data = new CreateAuctionDto(platformId, "Test item", DateTimeOffset.UtcNow.AddDays(1));

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);
        await auctionRepo.DidNotReceive().Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>());
    }

        [Fact] //TM-AUC-48
    public async Task TM_AUC_48_CreateAuction_ReturnsBadRequest_WhenDescriptionIs2001Chars()
    {
        // Given
        var description2001 = new string('a', 2001);
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;
        
        var data = new CreateAuctionDto(1, "Test game", DateTimeOffset.UtcNow.AddDays(1), description2001);

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);

        await auctionRepo.DidNotReceive().Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>(), Arg.Any<string?>());
    }


    [Fact]
    public async Task TM_AUC_49_CreateAuction_ReturnsCreated_WhenDescriptionIs2000Chars()
    {
        // Given
        var description2000 = new string('a', 2000);
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;
        
        var data = new CreateAuctionDto(1, "Test game", DateTimeOffset.UtcNow.AddDays(1), description2000);

        auctionRepo.Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>(), Arg.Any<string?>()).Returns(new Auction(1, "Test game", data.EndTime, 1, description2000));

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, statusResult.StatusCode);

        await auctionRepo.Received(1).Create(1, "Test game", data.EndTime, 1, description2000);

    }

    [Fact]
    public async Task TM_AUC_50_CreateAuction_ReturnsCreated_WhenDescriptionIsMissing()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;
        
        var data = new CreateAuctionDto(1, "Test game", DateTimeOffset.UtcNow.AddDays(1));

        auctionRepo.Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>(), Arg.Any<string?>()).Returns(new Auction(1, "Test game", data.EndTime, 1, null));

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, statusResult.StatusCode);

        await auctionRepo.Received(1).Create(1, "Test game", data.EndTime, 1, null);

    }

    [Fact]
    public async Task TM_AUC_56_CreateAuction_ReturnsBadRequest_WhenStartAmountIsBelowOne()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;

        var data = new CreateAuctionDto(1, "Old guitar", DateTimeOffset.UtcNow.AddDays(1), StartAmount: 0.99m);

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);

        await auctionRepo.DidNotReceive().Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>(), Arg.Any<string?>(), Arg.Any<decimal>());
    }

    [Fact]
    public async Task TM_AUC_57_CreateAuction_SendsStartAmountToRepository()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;

        var data = new CreateAuctionDto(1, "Old guitar", DateTimeOffset.UtcNow.AddDays(1), StartAmount: 100);

        auctionRepo.Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>(), Arg.Any<string?>(), Arg.Any<decimal>()).Returns(new Auction(1, "Old guitar", data.EndTime, 1));

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, statusResult.StatusCode);

        await auctionRepo.Received(1).Create(1, "Old guitar", data.EndTime, 1, null, 100);
    }
    
    [Fact] // TM-ADM-08
    public async Task TM_ADM_08_CancelledAuctionAfterEndTime_HasNoWinner()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var auction = new Auction(3, "Oil painting", DateTimeOffset.UtcNow.AddHours(-1), 1);
        var bids = new List<Bid> { new(2, 320m, DateTimeOffset.UtcNow.AddHours(-2), 4, 3) };
        auctionRepo.GetById(3).Returns(auction);
        auctionRepo.GetStatus(3).Returns("Cancelled");
        bidRepo.GetByAuction(3).Returns(bids);

        // When
        IResult result = await AuctionEndpoints.GetAuctionByIdAsync(3, auctionRepo, bidRepo);

        // Then
        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("winnerId").ValueKind);
        Assert.Equal("Cancelled", json.GetProperty("status").GetString());
    }

    [Fact]
    public async Task TM_AUC_71_SoldAuctionBeforeEndTime_HasWinner()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var auction = new Auction(3, "Oil painting", DateTimeOffset.UtcNow.AddHours(1), 1);
        var bids = new List<Bid> { new(2, 320m, DateTimeOffset.UtcNow.AddHours(-2), 4, 3) };
        auctionRepo.GetById(3).Returns(auction);
        auctionRepo.GetStatus(3).Returns("Sold");
        bidRepo.GetByAuction(3).Returns(bids);

        // When
        IResult result = await AuctionEndpoints.GetAuctionByIdAsync(3, auctionRepo, bidRepo);

        // Then
        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);
        Assert.Equal(4, json.GetProperty("winnerId").GetInt32());
        Assert.True(json.GetProperty("ended").GetBoolean());
    }

    [Fact]
    public async Task TM_AUC_67_CreateAuction_ReturnsBadRequest_WhenBuyNowIsLessThanStartAmount()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;

        var data = new CreateAuctionDto(1, "Old guitar", DateTimeOffset.UtcNow.AddDays(1), StartAmount: 100.00m, BuyNowAmount: 99.99m);

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, statusResult.StatusCode);

        await auctionRepo.DidNotReceive().Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>(), Arg.Any<string?>(), Arg.Any<decimal>(), Arg.Any<decimal?>());
    }

    [Fact]
    public async Task TM_AUC_68_CreateAuction_SendsBuyNowAmountToRepository()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var platformRepo = Substitute.For<IPlatformRepository>();
        platformRepo.Exists(Arg.Any<int>()).Returns(true);
        var context = new DefaultHttpContext();

        var session = Substitute.For<ISession>();
        session.TryGetValue("UserId", out Arg.Any<byte[]?>())
            .Returns(x => { x[1] = new byte[] {0, 0, 0, 1}; return true; });

        context.Session = session;

        var data = new CreateAuctionDto(1, "Old guitar", DateTimeOffset.UtcNow.AddDays(1), StartAmount: 100, BuyNowAmount: 150);

        auctionRepo.Create(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>(), Arg.Any<string?>(), Arg.Any<decimal>(), Arg.Any<decimal?>()).Returns(new Auction(1, "Old guitar", data.EndTime, 1));

        // When
        IResult result = await AuctionEndpoints.CreateAuctionAsync(data, context, auctionRepo, platformRepo);

        // Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, statusResult.StatusCode);

        await auctionRepo.Received(1).Create(1, "Old guitar", data.EndTime, 1, null, data.StartAmount, data.BuyNowAmount);
    }

    [Fact]
    public async Task TM_AUC_75_GetAuctionById_ReturnsStartAmountBuyNowAndPlatformId()
    {
        // Given
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var auction = new Auction(3, "Oil painting", DateTimeOffset.UtcNow.AddHours(1), 1,
            StartAmount: 199.50m, BuyNow: 500.25m, PlatformId: 2, Status: "Ongoing");
        auctionRepo.GetById(3).Returns(auction);
        auctionRepo.GetStatus(3).Returns("Ongoing");
        bidRepo.GetByAuction(3).Returns(new List<Bid>());

        // When
        IResult result = await AuctionEndpoints.GetAuctionByIdAsync(3, auctionRepo, bidRepo);

        // Then
        var valueResult = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var json = JsonSerializer.SerializeToElement(valueResult.Value);
        Assert.Equal(199.50m, json.GetProperty("StartAmount").GetDecimal());
        Assert.Equal(500.25m, json.GetProperty("BuyNow").GetDecimal());
        Assert.Equal(2, json.GetProperty("PlatformId").GetInt32());
    }
}

