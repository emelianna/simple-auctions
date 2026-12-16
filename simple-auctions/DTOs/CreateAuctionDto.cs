namespace SimpleAuctions.DTOs;

public record CreateAuctionDto(int PlatformId, string Name, DateTimeOffset EndTime, string? Description = null, decimal StartAmount = 1, decimal? BuyNowAmount = null);
