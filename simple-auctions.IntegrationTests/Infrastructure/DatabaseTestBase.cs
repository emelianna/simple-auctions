

namespace SimpleAuctions.IntegrationTests.Infrastructure;

public abstract class DatabaseTestBase : IAsyncLifetime
{
    protected TestDatabase Database { get; } = new();

    public Task InitializeAsync()
    {
        return Database.ResetAsync();
    }

    public Task DisposeAsync()
    {
        return Database.ResetAsync();
    }
}