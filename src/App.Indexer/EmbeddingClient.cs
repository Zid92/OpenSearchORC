using System.Net.Http.Json;
using System.Text.Json;

namespace App.Indexer;

public sealed class EmbeddingClient(IHttpClientFactory httpClientFactory)
{
    public async Task<float[]> GetEmbeddingAsync(string text, IndexerOptions options, CancellationToken ct)
    {
        var client = httpClientFactory.CreateClient();
        client.BaseAddress = new Uri("http://localhost:11434");

        var response = await client.PostAsJsonAsync("/api/embeddings", new
        {
            model = options.EmbeddingModel,
            prompt = text
        }, ct);

        if (!response.IsSuccessStatusCode)
        {
            return BuildZeroVector(options.EmbeddingDimensions);
        }

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        if (!doc.RootElement.TryGetProperty("embedding", out var embeddingNode) || embeddingNode.ValueKind != JsonValueKind.Array)
        {
            return BuildZeroVector(options.EmbeddingDimensions);
        }

        var data = embeddingNode.EnumerateArray().Select(x => x.GetSingle()).ToArray();
        if (data.Length == 0)
        {
            return BuildZeroVector(options.EmbeddingDimensions);
        }

        return data;
    }

    private static float[] BuildZeroVector(int dimensions)
    {
        return Enumerable.Repeat(0.0f, dimensions).ToArray();
    }
}
