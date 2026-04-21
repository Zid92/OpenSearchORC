using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace App.Data;

public static class DependencyInjection
{
    public static IServiceCollection AddAppData(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? "Host=localhost;Port=5432;Database=hybridsearch;Username=postgres;Password=postgres";

        services.AddDbContext<HybridSearchDbContext>(options => options.UseNpgsql(connectionString));
        return services;
    }
}
