using App.Data;
using App.Data.Seed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace App.Indexer;

public sealed class IndexerWorker(
    ILogger<IndexerWorker> logger,
    IConfiguration configuration,
    IServiceProvider services) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var options = configuration.GetSection("Indexer").Get<IndexerOptions>() ?? new IndexerOptions();

        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<HybridSearchDbContext>();
        var seeder = scope.ServiceProvider.GetRequiredService<DataSeeder>();
        var pdfBuilder = scope.ServiceProvider.GetRequiredService<PdfCorpusBuilder>();
        var bootstrapper = scope.ServiceProvider.GetRequiredService<OpenSearchBootstrapper>();
        var indexer = scope.ServiceProvider.GetRequiredService<OpenSearchIndexer>();

        logger.LogInformation("Applying migrations and seeding base data...");
        await dbContext.Database.MigrateAsync(cancellationToken);
        await seeder.SeedAsync(dbContext, options.EventsCount, options.ProductsCount, options.DocumentsCount, cancellationToken);
        
        logger.LogInformation("Generating PDF corpus for documents...");
        await pdfBuilder.GenerateAsync(dbContext, options.PdfStoragePath, cancellationToken);

        logger.LogInformation("Preparing OpenSearch indices...");
        await bootstrapper.EnsureIndicesAsync(options, cancellationToken);

        logger.LogInformation("Running full reindex to OpenSearch...");
        await indexer.RunFullReindexAsync(options, cancellationToken);

        logger.LogInformation("Indexing completed.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
