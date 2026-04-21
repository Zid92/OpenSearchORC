using System.Text;

namespace App.Indexer;

public sealed class OpenSearchBootstrapper(IHttpClientFactory httpClientFactory)
{
    public async Task EnsureIndicesAsync(IndexerOptions options, CancellationToken ct)
    {
        var client = httpClientFactory.CreateClient();
        client.BaseAddress = new Uri(options.OpenSearchBaseUrl);

        await EnsureIndexAsync(client, "events", BuildMapping(options.EmbeddingDimensions), ct);
        await EnsureIndexAsync(client, "products", BuildMapping(options.EmbeddingDimensions), ct);
        await EnsureIndexAsync(client, "documents", BuildMapping(options.EmbeddingDimensions), ct);
    }

    private static async Task EnsureIndexAsync(HttpClient client, string index, string mapping, CancellationToken ct)
    {
        var head = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, $"/{index}"), ct);
        if (head.IsSuccessStatusCode)
        {
            return;
        }

        var content = new StringContent(mapping, Encoding.UTF8, "application/json");
        var response = await client.PutAsync($"/{index}", content, ct);
        response.EnsureSuccessStatusCode();
    }

    private static string BuildMapping(int dimensions)
    {
        return $$"""
            {
              "settings": {
                "index": {
                  "knn": true
                }
              },
              "mappings": {
                "properties": {
                  "id": { "type": "keyword" },
                  "title": { "type": "text" },
                  "name": { "type": "text" },
                  "description": { "type": "text" },
                  "location": { "type": "text" },
                  "category": { "type": "keyword" },
                  "attributes": { "type": "object", "enabled": true },
                  "flavor_tags": { "type": "keyword" },
                  "file_name": { "type": "keyword" },
                  "file_path": { "type": "keyword" },
                  "company": { "type": "keyword" },
                  "doc_type": { "type": "keyword" },
                  "day_of_week": { "type": "keyword" },
                  "month": { "type": "integer" },
                  "is_carbonated": { "type": "boolean" },
                  "date_time": { "type": "date" },
                  "search_text": { "type": "text" },
                  "content": { "type": "text" },
                  "embedding": {
                    "type": "knn_vector",
                    "dimension": {{dimensions}}
                  }
                }
              }
            }
            """;
    }
}
