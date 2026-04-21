using System.Net.Http.Json;
using System.Text.Json;
using App.Api.Models;

namespace App.Api.Services;

public sealed class OllamaQueryParser(IHttpClientFactory httpClientFactory, IConfiguration configuration)
{
    public async Task<ParsedQuery> ParseAsync(string query, CancellationToken ct)
    {
        if (TryStrongRule(query, out var ruleBased))
        {
            return ruleBased;
        }

        var model = configuration["Llm:Model"] ?? "gemma3:4b";
        var client = httpClientFactory.CreateClient();
        client.BaseAddress = new Uri(configuration["Llm:BaseUrl"] ?? "http://localhost:11434");

        var prompt = $$"""
            You convert user search text to JSON for OpenSearch hybrid retrieval.
            Return only JSON:
            {
              "intent": "events|products|documents",
              "rewrittenQuery": "text",
              "filters": { "dayOfWeek":"", "month":"", "isCarbonated":"", "company":"", "docType":"" },
              "confidence": 0.0,
              "boostTerms": ["..."]
            }
            User query: {{query}}
            """;

        try
        {
            var response = await client.PostAsJsonAsync("/api/generate", new
            {
                model,
                stream = false,
                prompt
            }, ct);

            if (!response.IsSuccessStatusCode)
            {
                return FallbackParse(query);
            }

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var raw = json.RootElement.GetProperty("response").GetString();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return FallbackParse(query);
            }

            var start = raw.IndexOf('{');
            var end = raw.LastIndexOf('}');
            if (start < 0 || end <= start)
            {
                return FallbackParse(query);
            }

            var payload = raw[start..(end + 1)];
            var parsed = JsonSerializer.Deserialize<ParsedQuery>(payload, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return parsed is null || string.IsNullOrWhiteSpace(parsed.Intent)
                ? FallbackParse(query)
                : Normalize(parsed);
        }
        catch
        {
            return FallbackParse(query);
        }
    }

    private static ParsedQuery Normalize(ParsedQuery parsed)
    {
        var filters = parsed.Filters
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
            .ToDictionary(kv => kv.Key, kv => kv.Value.Trim().ToLowerInvariant());

        return parsed with
        {
            Intent = parsed.Intent.ToLowerInvariant(),
            Filters = filters,
            Confidence = Math.Clamp(parsed.Confidence, 0, 1)
        };
    }

    private static ParsedQuery FallbackParse(string query)
    {
        var lower = query.ToLowerInvariant();
        var intent = lower.Contains("invoice") || lower.Contains("pdf") || lower.Contains("contract") || lower.Contains("bill")
            ? "documents"
            : (lower.Contains("drink") || lower.Contains("juice") || lower.Contains("soda") || lower.Contains("orange"))
                ? "products"
                : "events";

        var filters = new Dictionary<string, string>();
        if (lower.Contains("friday"))
        {
            filters["dayOfWeek"] = "friday";
        }

        if (lower.Contains("march"))
        {
            filters["month"] = "3";
        }

        if (lower.Contains("no gas") || lower.Contains("non-carbonated") || lower.Contains("not carbonated"))
        {
            filters["isCarbonated"] = "false";
        }

        if (lower.Contains("diatom"))
        {
            filters["company"] = "diatom";
            filters["docType"] = "invoice";
        }

        return new ParsedQuery(intent, query, filters, 0.45, []);
    }

    private static bool TryStrongRule(string query, out ParsedQuery parsed)
    {
        var lower = query.ToLowerInvariant();
        var filters = new Dictionary<string, string>();

        if (lower.Contains("friday"))
        {
            filters["dayOfWeek"] = "friday";
            parsed = new ParsedQuery("events", query, filters, 0.95, ["friday", "events", "things to do"]);
            return true;
        }

        if (lower.Contains("orange") || lower.Contains("juice") || lower.Contains("drink") || lower.Contains("non-carbonated") || lower.Contains("no gas"))
        {
            if (lower.Contains("non-carbonated") || lower.Contains("no gas") || lower.Contains("not carbonated"))
            {
                filters["isCarbonated"] = "false";
            }

            parsed = new ParsedQuery("products", query, filters, 0.95, ["drink", "orange", "non-carbonated"]);
            return true;
        }

        if (lower.Contains("invoice") || lower.Contains("diatom") || lower.Contains("march") || lower.Contains("bill"))
        {
            if (lower.Contains("diatom"))
            {
                filters["company"] = "diatom";
            }

            filters["docType"] = "invoice";
            if (lower.Contains("march"))
            {
                filters["month"] = "3";
            }

            parsed = new ParsedQuery("documents", query, filters, 0.95, ["invoice", "documents", "diatom"]);
            return true;
        }

        parsed = null!;
        return false;
    }
}
