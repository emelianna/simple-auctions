using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace SimpleAuctions.IntegrationTests.Infrastructure;
public class TestDatabase
{
    public string ConnectionString {get;}

    public TestDatabase()
    {
        ConnectionString = Environment.GetEnvironmentVariable(
            "SIMPLE_AUCTIONS_TEST_CONNECTION_STRING")
            ?? throw new InvalidOperationException(
                "Missing test database connection string.");

        var settings = new MySqlConnectionStringBuilder(ConnectionString);

        if (settings.Database != "simple_auctions_test" ||
            settings.UserID != "auctionuser_test")
        {
            throw new InvalidOperationException(
                "Integration test must use simple_auctions_test and auctionuser_test");
        }
    }

    public IConfiguration CreateConfiguration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = ConnectionString
            })
            .Build();
    }
}
