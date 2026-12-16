namespace SimpleAuctions.DTOs;

public record MyAuctionDto(int Id, string Name, DateTimeOffset EndTime, int BidCount, decimal? CurrentPrice, 
    string Status, string? Description = null);