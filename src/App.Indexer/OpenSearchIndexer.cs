using System.Text;
using System.Text.Json;
using App.Data;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;

namespace App.Indexer;

public sealed class OpenSearchIndexer(
    HybridSearchDbContext dbContext,
    EmbeddingClient embeddingClient,
    IHttpClientFactory httpClientFactory)
{
    public async Task RunFullReindexAsync(IndexerOptions options, CancellationToken ct)
    {
        var client = httpClientFactory.CreateClient();
        client.BaseAddress = new Uri(options.OpenSearchBaseUrl);

        await BulkIndexEventsAsync(client, options, ct);
        await BulkIndexProductsAsync(client, options, ct);
        await BulkIndexDocumentsAsync(client, options, ct);
    }

    private async Task BulkIndexEventsAsync(HttpClient client, IndexerOptions options, CancellationToken ct)
    {
        var events = await dbContext.Events.AsNoTracking().ToListAsync(ct);
        var ndjson = new StringBuilder();

        foreach (var entity in events)
        {
            var searchText = $"{entity.Title}. {entity.Description}. {entity.Location}. {entity.DayOfWeek}";
            var embedding = await embeddingClient.GetEmbeddingAsync(searchText, options, ct);

            ndjson.AppendLine(JsonSerializer.Serialize(new { index = new { _index = "events", _id = entity.Id } }));
            ndjson.AppendLine(JsonSerializer.Serialize(new
            {
                id = entity.Id,
                title = entity.Title,
                description = entity.Description,
                location = entity.Location,
                day_of_week = entity.DayOfWeek.ToLowerInvariant(),
                month = entity.Month,
                date_time = entity.StartDateTimeUtc,
                search_text = searchText,
                embedding
            }));
        }

        await SendBulkAsync(client, ndjson.ToString(), ct);
    }

    private async Task BulkIndexProductsAsync(HttpClient client, IndexerOptions options, CancellationToken ct)
    {
        var products = await dbContext.Products.AsNoTracking().ToListAsync(ct);
        var ndjson = new StringBuilder();

        foreach (var entity in products)
        {
            var flavorTags = JsonSerializer.Deserialize<string[]>(entity.FlavorTags) ?? [];
            var searchText = $"{entity.Name}. {entity.Description}. {entity.Category}. {string.Join(", ", flavorTags)}";
            var embedding = await embeddingClient.GetEmbeddingAsync(searchText, options, ct);

            ndjson.AppendLine(JsonSerializer.Serialize(new { index = new { _index = "products", _id = entity.Id } }));
            ndjson.AppendLine(JsonSerializer.Serialize(new
            {
                id = entity.Id,
                name = entity.Name,
                description = entity.Description,
                category = entity.Category,
                attributes = JsonSerializer.Deserialize<object>(entity.AttributesJson),
                flavor_tags = flavorTags,
                is_carbonated = entity.IsCarbonated,
                search_text = searchText,
                embedding
            }));
        }

        await SendBulkAsync(client, ndjson.ToString(), ct);
    }

    private async Task BulkIndexDocumentsAsync(HttpClient client, IndexerOptions options, CancellationToken ct)
    {
        var docs = await dbContext.Documents.AsNoTracking().ToListAsync(ct);
        var ndjson = new StringBuilder();

        foreach (var entity in docs)
        {
            var extractedContent = ExtractPdfText(entity.FilePath);
            var searchText = $"{entity.Title}. {entity.Description}. {entity.Company}. {entity.DocType}. {extractedContent}";
            var embedding = await embeddingClient.GetEmbeddingAsync(searchText, options, ct);

            ndjson.AppendLine(JsonSerializer.Serialize(new { index = new { _index = "documents", _id = entity.Id } }));
            ndjson.AppendLine(JsonSerializer.Serialize(new
            {
                id = entity.Id,
                title = entity.Title,
                file_name = entity.FileName,
                file_path = entity.FilePath,
                description = entity.Description,
                company = entity.Company,
                doc_type = entity.DocType,
                month = entity.DocDateUtc.Month,
                date_time = entity.DocDateUtc,
                content = extractedContent,
                search_text = searchText,
                embedding
            }));
        }

        await SendBulkAsync(client, ndjson.ToString(), ct);
    }

    private static string ExtractPdfText(string filePath)
    {
        var fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
        {
            return string.Empty;
        }

        using var doc = PdfDocument.Open(fullPath);
        return string.Join(" ", doc.GetPages().Select(x => x.Text).Take(10));
    }

    private static async Task SendBulkAsync(HttpClient client, string payload, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return;
        }

        var response = await client.PostAsync("/_bulk", new StringContent(payload, Encoding.UTF8, "application/x-ndjson"), ct);
        response.EnsureSuccessStatusCode();
    }
}
