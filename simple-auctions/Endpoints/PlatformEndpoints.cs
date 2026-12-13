using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class PlatformEndpoints
{
    public static void MapPlatformEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/platforms");
        
        group.MapGet("", GetAllPlatformsAsync);
        
    }
    public static async Task<IResult> GetAllPlatformsAsync(IPlatformRepository repository)
    {
       return Results.Ok(await repository.GetAll());
    }
}