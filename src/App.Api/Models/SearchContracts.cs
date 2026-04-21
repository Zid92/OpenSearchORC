namespace App.Api.Models;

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
