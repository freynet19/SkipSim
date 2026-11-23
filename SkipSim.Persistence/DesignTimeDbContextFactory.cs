using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SkipSim.Persistence;

/// <summary>Lets `dotnet ef migrations add` build the context; it never connects to a database.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<SkipSimDbContext>
{
    public SkipSimDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SkipSimDbContext>();
        SkipSimDbContext.Configure(options, "Host=localhost;Database=skipsim");
        return new SkipSimDbContext(options.Options);
    }
}
