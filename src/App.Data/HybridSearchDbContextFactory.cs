using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace App.Data;

public sealed class HybridSearchDbContextFactory : IDesignTimeDbContextFactory<HybridSearchDbContext>
{
    public HybridSearchDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<HybridSearchDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=hybridsearch;Username=postgres;Password=postgres");
        return new HybridSearchDbContext(optionsBuilder.Options);
    }
}
