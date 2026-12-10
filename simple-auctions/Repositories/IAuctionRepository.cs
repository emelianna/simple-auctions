using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public interface IAuctionRepository
{
    Task<List<Auction>> GetAll();
    Task<Auction?> GetById(int id);
    Task<Auction> Create(string name, DateTimeOffset endTime, int sellerId);
    Task<List<Auction>> GetByBidder(int buyerId);
    Task<List<Auction>> GetBySeller(int sellerId);
}