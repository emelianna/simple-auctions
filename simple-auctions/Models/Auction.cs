namespace SimpleAuctions.Models;

public record Auction(int Id, string Name, DateTimeOffset EndTime, int SellerId, string? Description = null, decimal StartAmount = 1, decimal? BuyNow = null, int? PlatformId = null, string? Status = null);
