using System.Text;
using System.Text.Json;
using App.Api.Models;

namespace App.Api.Services;

public sealed class HybridSearchService(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    EmbeddingClient embeddingClient)
{
    public async Task<IReadOnlyList<SearchResultItem>> SearchAsync(ParsedQuery parsedQuery, int size, CancellationToken ct)
    {
        var client = httpClientFactory.CreateClient();
        client.BaseAddress = new Uri(configuration["OpenSearch:BaseUrl"] ?? "http://localhost:9200");

        var embedding = await embeddingClient.GetEmbeddingAsync(parsedQuery.RewrittenQuery, ct);
        var fallbackToAll = parsedQuery.Confidence < 0.60;

        if (fallbackToAll)
        {
            var merged = new List<SearchResultItem>();
            foreach (var candidate in new[] { "events", "products", "documents" })
            {
                var queryJson = BuildHybridQuery(candidate, parsedQuery, size, embedding);
                var result = await ExecuteSearchAsync(client, candidate, parsedQuery.Intent, queryJson, ct);
                merged.AddRange(result);
            }

            return merged
                .OrderByDescending(x => x.Score)
                .Take(size)
                .ToList();
        }

        var index = ResolveIndex(parsedQuery.Intent);
        var singleQuery = BuildHybridQuery(index, parsedQuery, size, embedding);
        var primary = await ExecuteSearchAsync(client, index, parsedQuery.Intent, singleQuery, ct);
        if (primary.Count > 0)
        {
            return primary;
        }

        var filteredFallback = BuildMatchAllQuery(size, BuildFilters(index, parsedQuery.Filters));
        var filteredResults = await ExecuteSearchAsync(client, index, parsedQuery.Intent, filteredFallback, ct);
        if (filteredResults.Count > 0)
        {
            return filteredResults;
        }

        var broadFallback = BuildMatchAllQuery(size, []);
        return await ExecuteSearchAsync(client, index, parsedQuery.Intent, broadFallback, ct);
    }

    private static string ResolveIndex(string intent)
    {
        return intent switch
        {
            "products" => "products",
            "documents" => "documents",
            _ => "events"
        };
    }

    private static async Task<IReadOnlyList<SearchResultItem>> ExecuteSearchAsync(
        HttpClient client,
        string index,
        string fallbackType,
        string queryJson,
        CancellationToken ct)
    {
        var response = await client.PostAsync($"/{index}/_search", new StringContent(queryJson, Encoding.UTF8, "application/json"), ct);
        response.EnsureSuccessStatusCode();

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var hits = json.RootElement.GetProperty("hits").GetProperty("hits");

        var result = new List<SearchResultItem>();
        foreach (var hit in hits.EnumerateArray())
        {
            var source = hit.GetProperty("_source");
            var id = source.GetProperty("id").ToString();
            var hitIndex = hit.TryGetProperty("_index", out var idxNode) ? idxNode.GetString() ?? index : index;
            var resultType = hitIndex switch
            {
                "events" => "events",
                "products" => "products",
                "documents" => "documents",
                _ => fallbackType
            };
            var title = source.TryGetProperty("title", out var titleNode) ? titleNode.GetString() : source.GetProperty("name").GetString();
            var description = source.TryGetProperty("description", out var descNode) ? descNode.GetString() : string.Empty;
            var filePath = source.TryGetProperty("file_path", out var pathNode) ? pathNode.GetString() : null;
            var extra = source.TryGetProperty("location", out var locationNode)
                ? locationNode.GetString()
                : source.TryGetProperty("category", out var categoryNode)
                    ? categoryNode.GetString()
                    : source.TryGetProperty("company", out var companyNode)
                        ? companyNode.GetString()
                        : null;

            result.Add(new SearchResultItem(
                id,
                resultType,
                title ?? string.Empty,
                description ?? string.Empty,
                extra,
                filePath,
                hit.GetProperty("_score").GetDouble()));
        }

        return result;
    }

    private static string BuildHybridQuery(string index, ParsedQuery parsed, int size, float[] embedding)
    {
        var filters = BuildFilters(index, parsed.Filters);
        var should = new List<object>();
        should.Add(new
        {
            multi_match = new
            {
                query = parsed.RewrittenQuery,
                fields = new[] { "search_text^2", "title^2", "name^2", "description", "content" },
                fuzziness = "AUTO"
            }
        });

        if (embedding.Length > 0)
        {
            should.Add(new
            {
                knn = new
                {
                    embedding = new
                    {
                        vector = embedding,
                        k = Math.Max(size * 3, 50)
                    }
                }
            });
        }

        var body = JsonSerializer.Serialize(new
        {
            size,
            query = new
            {
                @bool = new
                {
                    filter = filters,
                    should,
                    minimum_should_match = 1
                }
            }
        });

        return body;
    }

    private static List<object> BuildFilters(string index, Dictionary<string, string> filters)
    {
        var result = new List<object>();
        if (filters.TryGetValue("dayOfWeek", out var day) || filters.TryGetValue("dayofweek", out day))
        {
            result.Add(new { term = new Dictionary<string, string> { ["day_of_week"] = day } });
        }

        if (filters.TryGetValue("month", out var month) && int.TryParse(month, out var monthNumber))
        {
            result.Add(new { term = new Dictionary<string, int> { ["month"] = monthNumber } });
        }

        if (filters.TryGetValue("isCarbonated", out var isCarbonated) || filters.TryGetValue("iscarbonated", out isCarbonated))
        {
            if (bool.TryParse(isCarbonated, out var parsedBool))
            {
                result.Add(new { term = new Dictionary<string, bool> { ["is_carbonated"] = parsedBool } });
            }
        }

        if (index == "documents")
        {
            if (filters.TryGetValue("company", out var company))
            {
                result.Add(new { term = new Dictionary<string, string> { ["company"] = company } });
            }

            if (filters.TryGetValue("docType", out var docType) || filters.TryGetValue("doctype", out docType))
            {
                result.Add(new { term = new Dictionary<string, string> { ["doc_type"] = docType } });
            }
        }

        return result;
    }

    private static string BuildMatchAllQuery(int size, List<object> filters)
    {
        return JsonSerializer.Serialize(new
        {
            size,
            query = new
            {
                @bool = new
                {
                    filter = filters,
                    must = new object[]
                    {
                        new { match_all = new { } }
                    }
                }
            }
        });
    }
}
