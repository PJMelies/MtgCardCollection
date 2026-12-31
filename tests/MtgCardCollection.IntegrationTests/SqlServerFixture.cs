using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MtgCardCollection.Infrastructure.Persistence;

namespace MtgCardCollection.IntegrationTests;

/// <summary>
/// Creates and migrates <c>MtgCardCollection_Tests</c> on the local SQL Server once per test run.
/// Override with the <c>MTG_TEST_CONNECTION</c> environment variable (local instances only).
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime, IDbContextFactory<AppDbContext>
{
    private const string DefaultConnection =
        "Server=localhost;Database=MtgCardCollection_Tests;Trusted_Connection=True;TrustServerCertificate=True";

    private readonly DbContextOptions<AppDbContext> _options;

    public SqlServerFixture()
    {
        var connectionString = Environment.GetEnvironmentVariable("MTG_TEST_CONNECTION") ?? DefaultConnection;
        var database = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        if (!database.EndsWith("_Tests", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Refusing to run integration tests against '{database}'; use a *_Tests database.");
        }

        _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connectionString).Options;
    }

    public AppDbContext CreateDbContext() => new(_options);

    public async Task InitializeAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>Deletes all rows, children first.</summary>
    public async Task ResetAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.ExecuteSqlRawAsync(
            """
            DELETE FROM Decks;
            DELETE FROM Cards;
            DELETE FROM CollectionEntries;
            DELETE FROM UserLogins;
            DELETE FROM AppUsers;
            DELETE FROM Printings;
            """);
    }
}

[CollectionDefinition(Name)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "SqlServer";
}

/// <summary>Base class: every test starts with empty tables.</summary>
[Collection(SqlServerCollection.Name)]
public abstract class DatabaseTest(SqlServerFixture db) : IAsyncLifetime
{
    protected SqlServerFixture Db { get; } = db;

    public Task InitializeAsync() => Db.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;
}
