using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace SimpleAuctions.IntegrationTests.Infrastructure;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly TestDatabase _database;

    public ApiFactory(TestDatabase database)
    {
        _database = database;
        ClientOptions.BaseAddress = new Uri("https://localhost");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" (not Development) so user secrets are not loaded and the dev database
        // can never be used by mistake. Note: outside Development the session cookie is
        // Secure-only, so the factory gives its clients an https base address (see constructor).
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = _database.ConnectionString
            });
        });
    }
}