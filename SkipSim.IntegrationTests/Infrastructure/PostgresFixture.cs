using Microsoft.EntityFrameworkCore;
using SkipSim.Persistence;
using Testcontainers.PostgreSql;

namespace SkipSim.IntegrationTests.Infrastructure;

/// <summary>A throwaway PostgreSQL in Docker with the app's migrations applied, one per test class.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17").Build();
    private IDbContextFactory<SkipSimDbContext> _contexts = null!;

    public SemesterRepository Repository { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var options = new DbContextOptionsBuilder<SkipSimDbContext>();
        SkipSimDbContext.Configure(options, _container.GetConnectionString());
        _contexts = new DbContextFactory(options.Options);
        Repository = new SemesterRepository(_contexts, new SteppingClock());

        await Repository.PrepareDatabaseAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public async Task DeleteAllSemestersAsync()
    {
        await using var db = await _contexts.CreateDbContextAsync();
        await db.Database.ExecuteSqlRawAsync("TRUNCATE semesters RESTART IDENTITY CASCADE");
    }

    private sealed class DbContextFactory(DbContextOptions<SkipSimDbContext> options) : IDbContextFactory<SkipSimDbContext>
    {
        public SkipSimDbContext CreateDbContext() => new(options);
    }
}
