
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
    //calculate sample data scoring

    private int CalculateRelevanceScore(string title, string snippet)
    {
        var text = $"{title} {snippet}".ToLowerInvariant();
        int score = 0;

        if (text.Contains("tender")) score += 30;
        if (text.Contains("invitation for bids")) score += 30;
        if (text.Contains("request for proposal")) score += 25;
        if (text.Contains("rfp")) score += 15;

        if (text.Contains("engineering procurement construction")) score += 25;
        if (text.Contains("power plant")) score += 20;
        if (text.Contains("oil and gas")) score += 20;
        if (text.Contains("petrochemical")) score += 20;
        if (text.Contains("fertilizer")) score += 20;

        return Math.Min(score, 100);
    }


    /// read data from  sample data and return the list of tenders

    public async Task<List<TenderSearchResult>> GetSampleResultsAsync()
    {
        var filePath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "TestData",
            "sample-search-results.json"
        );

        var json = await File.ReadAllTextAsync(filePath);
        //json object to c#object
        var results = JsonSerializer.Deserialize<List<TenderSearchResult>>(
            json,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }
        );

        return (results ?? new List<TenderSearchResult>())
    .Where(r =>
        !r.Title.Contains("complete guide", StringComparison.OrdinalIgnoreCase) &&
        !r.Title.Contains("understanding the", StringComparison.OrdinalIgnoreCase) &&
        !r.Title.Contains("what is epc", StringComparison.OrdinalIgnoreCase) &&
        !r.Title.Contains("epc explained", StringComparison.OrdinalIgnoreCase))
    .Select(r => r with
    {
        RelevanceScore = CalculateRelevanceScore(r.Title, r.Snippet)
    })
    .OrderByDescending(r => r.RelevanceScore)
    .ToList();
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
                var lowerTitle = title.ToLowerInvariant();

                if (lowerTitle.Contains("complete guide") ||
                    lowerTitle.Contains("understanding the") ||
                    lowerTitle.Contains("what is epc") ||
                    lowerTitle.Contains("epc explained"))
                {
                    continue;
                }
                if (!string.IsNullOrWhiteSpace(link))
                {

                    int score = CalculateRelevanceScore(title, snippet);
                    results.Add(new TenderSearchResult(title, link, snippet, score));

                }
            }
        }
        var sortedResults = results
     .OrderByDescending(r => r.RelevanceScore)
     .ToList();

        _cache.Set(cacheKey, sortedResults, TimeSpan.FromHours(24));

        return sortedResults;
    }
}

public record TenderSearchResult(
    string Title,
    string Link,
    string Snippet,
     int RelevanceScore = 0
);
