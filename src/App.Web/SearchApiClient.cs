using System.Net.Http.Json;

namespace HybridSearch.Web;

public sealed class SearchApiClient(IHttpClientFactory factory)
{
    public async Task<SearchResponse?> SearchAsync(string query, CancellationToken ct = default)
    {
        var client = factory.CreateClient("search-api");
        var response = await client.PostAsJsonAsync("/search", new SearchRequest(query, 10), ct);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<SearchResponse>(cancellationToken: ct);
    }
}

public sealed record SearchRequest(string Query, int Size = 10);

public sealed record ParsedQuery(
    string Intent,
    string RewrittenQuery,
    Dictionary<string, string> Filters,
    double Confidence,
    string[] BoostTerms);

public sealed record SearchResultItem(
    string Id,
    string Type,
    string Title,
    string Description,
    string? Extra,
    string? FilePath,
    double Score);

public sealed record SearchResponse(
    string Query,
    ParsedQuery Parsed,
    IReadOnlyList<SearchResultItem> Results);
