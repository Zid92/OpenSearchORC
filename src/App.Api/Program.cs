using App.Api.Models;
using App.Api.Services;
using App.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddAppData(builder.Configuration);
builder.Services.AddHttpClient();
builder.Services.AddScoped<OllamaQueryParser>();
builder.Services.AddScoped<EmbeddingClient>();
builder.Services.AddScoped<HybridSearchService>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("web", policy => policy
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowAnyOrigin());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("web");

app.MapGet("/health", async (HybridSearchDbContext db, CancellationToken ct) =>
{
    var canConnect = await db.Database.CanConnectAsync(ct);
    return Results.Ok(new { database = canConnect ? "ok" : "unreachable" });
});

app.MapPost("/search", async (
    SearchRequest request,
    OllamaQueryParser parser,
    HybridSearchService search,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Query))
    {
        return Results.BadRequest("Query is required");
    }

    var parsed = await parser.ParseAsync(request.Query, ct);
    var results = await search.SearchAsync(parsed, request.Size, ct);
    return Results.Ok(new SearchResponse(request.Query, parsed, results));
});

app.Run();
