using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");
        group.MapGet("/my-auctions", GetMyAuctionsAsync);
        group.MapGet("", GetAllAuctionsAsync);
        group.MapGet("/{id:int}", GetAuctionByIdAsync);
        group.MapGet("/my-bids", GetMyBidAuctionsAsync);
        group.MapPost("", CreateAuctionAsync);
        group.MapPost("/{id:int}/cancel", CancelAuctionAsync);
    }
    public static async Task<IResult> GetAuctionByIdAsync(int id, IAuctionRepository auctions, IBidRepository bids)
    {
        var auction = await auctions.GetById(id);
        if (auction is null) return Results.NotFound();
        var history = await bids.GetByAuction(id);
        var status = await auctions.GetStatus(id);
        bool ended = DateTimeOffset.UtcNow >= auction.EndTime || status == "Sold";
        bool cancelled = status == "Cancelled";
        var highest = history.FirstOrDefault();
        return Results.Ok(new
        {
            auction.Id, auction.Name, auction.Description, auction.EndTime, auction.SellerId,
            auction.StartAmount, auction.BuyNow, auction.PlatformId,
            ended, currentPrice = highest?.Amount,
            winnerId = ended && !cancelled ? highest?.BuyerId : null,
            status,
            bids = history
        });
    }
    public static async Task<IResult> GetAllAuctionsAsync(IAuctionRepository repository, string? sort = null, string? status = null, int? platformId = null)
    {
       return Results.Ok(await repository.GetAll(sort, status, platformId));
    }
    public static async Task<IResult> CreateAuctionAsync(CreateAuctionDto data, HttpContext context, IAuctionRepository auctionRepository, IPlatformRepository platformRepository)
        {
        int? sellerId = context.Session.GetInt32("UserId");
        if (sellerId is null) return Results.Unauthorized();
        if (string.IsNullOrWhiteSpace(data.Name) || data.Name.Trim().Length > 200
                || data.EndTime <= DateTimeOffset.UtcNow || data.EndTime.Year < 1000)
                return Results.BadRequest(new { message = "Name (1–200 characters) and a future endTime are required." });
        if (data.Description?.Trim().Length > 2000)
            return Results.BadRequest(new { message = "Description can be at most 2000 characters." });
        if (data.EndTime > DateTimeOffset.UtcNow.AddDays(7))
                return Results.BadRequest(new { message = "endTime can be at most 7 days from now." });
        if (!PlatformRules.Validate(data.PlatformId))
            return Results.BadRequest(new { message = "PlatformId number has to be higher than 0."});
        if (!await platformRepository.Exists(data.PlatformId))
            return Results.BadRequest(new { message = "Platform does not exist."});
        string? startAmountError = AuctionRules.ValidateStartAmount(data.StartAmount);
        if (startAmountError is not null)
            return Results.BadRequest(new { message = startAmountError });
        string? buyNowAmountError = AuctionRules.ValidateBuyNowAmount(data.BuyNowAmount, data.StartAmount);
        if (buyNowAmountError is not null)
            return Results.BadRequest(new { message = buyNowAmountError });
        var auction = await auctionRepository.Create(data.PlatformId, data.Name.Trim(), data.EndTime, sellerId.Value, data.Description?.Trim(), data.StartAmount, data.BuyNowAmount);
        return Results.Created($"/api/auctions/{auction.Id}", auction);
    }
    public static async Task<IResult> GetMyBidAuctionsAsync(HttpContext context, IAuctionRepository repository)
    {
        int? userId = context.Session.GetInt32("UserId");
        if (userId is null) return Results.Unauthorized();
        return Results.Ok(await repository.GetByBidder(userId.Value));
    }
    
    public static async Task<IResult> GetMyAuctionsAsync(HttpContext context, IAuctionRepository repository)
    {
        int? userId = context.Session.GetInt32("UserId");
        if (userId is null) return Results.Unauthorized();
        // Get the auctions where the logged-in user is the seller
        return Results.Ok(await repository.GetBySeller(userId.Value));
    }

    public static async Task<IResult> CancelAuctionAsync(int id, HttpContext context, IAuctionRepository auctions, IUserRepository users)
    {
        int? userId = context.Session.GetInt32("UserId");
        if (userId is null) return Results.Unauthorized();
        if (!await users.IsAdmin(userId.Value)) return Results.Json(new { message = "Only admins can cancel auctions." }, statusCode: 403);
        var auction = await auctions.GetById(id);
        if (auction is null) return Results.NotFound();
        if (!await auctions.Cancel(id)) return Results.BadRequest(new { message = "Auction is not ongoing." });
        return Results.Ok();
    }
}