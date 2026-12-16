
using System.Text.Json;

using Microsoft.Extensions.Caching.Memory;
namespace TenderApi.Services;

public class TenderSearchService
{
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;

    public TenderSearchService(HttpClient httpClient, IMemoryCache cache)
    {
        _httpClient = httpClient;
        _cache = cache;
    }

    public async Task<List<TenderSearchResult>> SearchAsync(string keyword)
    {


        var cacheKey = $"tender_search_{keyword.Trim().ToLowerInvariant()}";

        if (_cache.TryGetValue(cacheKey, out List<TenderSearchResult>? cachedResults)
            && cachedResults != null)
        {
            return cachedResults;
        }

        var apiKey = Environment.GetEnvironmentVariable("SERPAPI_KEY");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("SerpAPI key is missing.");
        }
        var query = $"{keyword} \"invitation for bids\" OR \"tender notice\" OR \"request for proposal\"";
        if (keyword.Contains("Middle East", StringComparison.OrdinalIgnoreCase))
        {
            query += " Saudi Arabia UAE Qatar Oman Kuwait Bahrain";
            query += " -site:gov.in";
        }
        else if (keyword.Contains("Africa", StringComparison.OrdinalIgnoreCase))
        {
            query += " South Africa Kenya Nigeria Egypt Morocco";
            query += " -site:gov.in";
        }
        var url = "https://serpapi.com/search.json"
            + "?engine=google"
            + "&q=" + Uri.EscapeDataString(query)
            + "&api_key=" + Uri.EscapeDataString(apiKey);

        using var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync()
        );

        var results = new List<TenderSearchResult>();

        if (json.RootElement.TryGetProperty("organic_results", out var items))
        {
            foreach (var item in items.EnumerateArray())
            {
                var title = item.TryGetProperty("title", out var t)
                    ? t.GetString() ?? ""
                    : "";

                var link = item.TryGetProperty("link", out var l)
                    ? l.GetString() ?? ""
                    : "";

                var snippet = item.TryGetProperty("snippet", out var s)
                    ? s.GetString() ?? ""
                    : "";

                if (!string.IsNullOrWhiteSpace(link))
                {
                    results.Add(new TenderSearchResult(title, link, snippet));
                }
            }
        }
        _cache.Set(
            cacheKey,
            results,
            TimeSpan.FromHours(24)
        );
        return results;
    }
}

public record TenderSearchResult(
    string Title,
    string Link,
    string Snippet
);
