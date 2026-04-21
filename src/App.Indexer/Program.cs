using App.Data;
using App.Data.Seed;
using App.Indexer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<IndexerOptions>(builder.Configuration.GetSection("Indexer"));
builder.Services.AddAppData(builder.Configuration);
builder.Services.AddHttpClient();
builder.Services.AddScoped<DataSeeder>();
builder.Services.AddScoped<PdfCorpusBuilder>();
builder.Services.AddScoped<EmbeddingClient>();
builder.Services.AddScoped<OpenSearchBootstrapper>();
builder.Services.AddScoped<OpenSearchIndexer>();
builder.Services.AddHostedService<IndexerWorker>();

await builder.Build().RunAsync();
