using SimpleAuctions.Models;
using SimpleAuctions.DTOs;

namespace SimpleAuctions.Repositories;

public interface IAuctionRepository
{
    Task<List<Auction>> GetAll(string? sort = null, string? status = null, int? platformId = null);
    Task<Auction?> GetById(int id);
    Task<Auction> Create(int platformId, string name, DateTimeOffset endTime, int sellerId, string? description = null, decimal startAmount = 1, decimal? buyNowAmount = null);
    Task<List<Auction>> GetByBidder(int buyerId);
    Task<List<MyAuctionDto>> GetBySeller(int sellerId);
    Task<bool> Cancel(int id);
    Task<string?> GetStatus(int id);
}