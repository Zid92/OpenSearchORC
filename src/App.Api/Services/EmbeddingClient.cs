using System.Net.Http.Json;
using System.Text.Json;

namespace App.Api.Services;

public sealed class EmbeddingClient(IHttpClientFactory httpClientFactory, IConfiguration configuration)
{
    public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken ct)
    {
        var client = httpClientFactory.CreateClient();
        client.BaseAddress = new Uri(configuration["Llm:BaseUrl"] ?? "http://localhost:11434");
        var model = configuration["Llm:EmbeddingModel"] ?? "nomic-embed-text";

        try
        {
            var response = await client.PostAsJsonAsync("/api/embeddings", new { model, prompt = text }, ct);
            if (!response.IsSuccessStatusCode)
            {
                return [];
            }

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            if (!doc.RootElement.TryGetProperty("embedding", out var node) || node.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            return node.EnumerateArray().Select(x => x.GetSingle()).ToArray();
        }
        catch
        {
            return [];
        }
    }
}
