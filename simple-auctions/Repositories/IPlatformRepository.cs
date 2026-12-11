using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public interface IPlatformRepository
{
    Task<List<Platform>> GetAll();
}