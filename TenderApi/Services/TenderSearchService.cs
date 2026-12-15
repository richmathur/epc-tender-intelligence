
using System.Text.Json;

namespace TenderApi.Services;

public class TenderSearchService
{
    private readonly HttpClient _httpClient;

    public TenderSearchService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<TenderSearchResult>> SearchAsync(string keyword)
    {
        var apiKey = Environment.GetEnvironmentVariable("SERPAPI_KEY");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("SerpAPI key is missing.");
        }

        var query = $"{keyword} tender site:gov.in";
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

        return results;
    }
}

public record TenderSearchResult(
    string Title,
    string Link,
    string Snippet
);
