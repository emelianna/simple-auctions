namespace SimpleAuctions.DTOs;

public record MyAuctionDto(int Id, int PlatformId, string Name, DateTimeOffset EndTime, int BidCount, decimal? CurrentPrice, 
    string Status, string? Description = null, decimal? BuyNow = null);