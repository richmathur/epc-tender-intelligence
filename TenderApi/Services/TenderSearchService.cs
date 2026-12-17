
using System.Text.Json;

using Microsoft.Extensions.Caching.Memory;
namespace TenderApi.Services;

public class TenderSearchService
{
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly OllamaService _ollamaService;

    public TenderSearchService(HttpClient httpClient, IMemoryCache cache, OllamaService ollamaService)
    {
        _httpClient = httpClient;
        _cache = cache;
        _ollamaService = ollamaService;
    }
    //Industry-specific Relevance Scoring by adding keywords related to the industry and tendering process. The scoring system is designed to prioritize tenders that are more relevant to the user's search query, especially those that contain specific phrases or keywords commonly associated with tenders and procurement processes.

    private string[] GetIndustryKeywords(string industry)
    {
        return industry.ToLowerInvariant() switch
        {
            "oil and gas" => new[]
            {
            "refinery", "pipeline", "gas processing",
            "lng", "offshore", "oil and gas"
        },

            "thermal power" => new[]
            {
            "thermal power", "power plant",
            "boiler", "turbine", "coal power"
        },

            "fertilizers" => new[]
            {
            "fertilizer", "ammonia", "urea plant"
        },

            "petrochemicals" => new[]
            {
            "petrochemical", "ethylene", "polymer plant"
        },
            "metals and minerals" => new[]
            {
    "steel plant", "mining", "mineral processing",
    "aluminium smelter", "iron ore", "copper plant"
},

            "semiconductors" => new[]
            {
    "semiconductor", "chip fabrication",
    "wafer fab", "cleanroom", "semiconductor plant"
},

            "process plants" => new[]
            {
    "process plant", "industrial plant",
    "chemical processing", "plant construction"
},
            _ => Array.Empty<string>()
        };
    }


    //calculate sample data scoring

    private int CalculateRelevanceScore(string title, string snippet, string industry = "")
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

        var industryKeywords = GetIndustryKeywords(industry);

        int matchedKeywords = industryKeywords.Count(
            word => text.Contains(word, StringComparison.OrdinalIgnoreCase)
        );

        score += Math.Min(matchedKeywords * 15, 45);

        return Math.Min(score, 100);
    }


    /// read data from  sample data and return the list of tenders

    public async Task<List<TenderSearchResult>> GetSampleResultsAsync(string industry = "",
    int minScore = 50)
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
        RelevanceScore = CalculateRelevanceScore(r.Title, r.Snippet, industry)
    })
    .Where(r => r.RelevanceScore >= minScore)
    .OrderByDescending(r => r.RelevanceScore)
    .ToList();
    }

    public async Task<List<TenderSearchResult>> SearchAsync(string keyword, string industry = "")
    {

        var cacheKey = $"tender_search_{keyword.Trim().ToLowerInvariant()}_{industry.Trim().ToLowerInvariant()}";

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

                    int score = CalculateRelevanceScore(title, snippet, industry);

                    bool isOfficialDomain = IsKnownOfficialPortal(link);

                    results.Add(new TenderSearchResult(
                        title,
                        link,
                        snippet,
                        score,
                        VerificationStatus: isOfficialDomain
                            ? "Verification Pending"
                            : "Not Verified",
                        IsKnownOfficialPortalLink: isOfficialDomain,IsTenderAggregator: IsTenderListingPage(link)
                    ));


                }
            }
        }


        results = results
            .OrderByDescending(GetAiPriority)
            .ThenByDescending(r => r.RelevanceScore)
            .ToList();
        for (int i = 0; i < Math.Min(results.Count, 5); i++)
        {
            try
            {
                var classification = await _ollamaService.ClassifyAsync(
                    results[i].Title,
                    results[i].Snippet);

                results[i] = results[i] with
                {
                    AiClassification = classification
                };
            }
            catch (Exception)
            {
                results[i] = results[i] with
                {
                    AiClassification = "UNCERTAIN"
                };
            }
        }

        var sortedResults = results
     .OrderByDescending(r => r.RelevanceScore)
     .ToList();

        _cache.Set(cacheKey, sortedResults, TimeSpan.FromHours(24));

        return sortedResults;
    }

    private static int GetAiPriority(TenderSearchResult result)
    {
        var text = $"{result.Title} {result.Snippet}"
            .ToLowerInvariant();

        string[] tenderSignals =
        {
        "official tender notice",
        "invitation for bids",
        "invitation to tender",
        "request for proposal",
        "inviting bids"
    };

        string[] negativeSignals =
        {
        "no invitation for bids",
        "no procurement notice",
        "no bids are invited",
        "not a tender notice"
    };

        bool hasNegative = negativeSignals.Any(text.Contains);
        bool hasTenderSignal = tenderSignals.Any(text.Contains);

        int priority = result.RelevanceScore;

        if (hasTenderSignal && !hasNegative)
        {
            priority += 100;
        }

        return priority;
    }

    public async Task<List<TenderSearchResult>> SearchOfflineAsync()
    {
        // Read all sample results without minimum-score filtering.
        var results = await GetSampleResultsAsync(minScore: 0);
        results = results
    .Select(r => r with
    {
        IsKnownOfficialPortalLink = IsKnownOfficialPortal(r.Link),
         IsTenderAggregator = IsTenderListingPage(r.Link)
    })
    .ToList();

        // Highest keyword relevance first.
        results = results
          .OrderByDescending(GetAiPriority)
          .ThenByDescending(r => r.RelevanceScore)
          .ToList();

        // Classify only the top 5 results using Ollama.
        for (int i = 0; i < Math.Min(results.Count, 5); i++)
        {
            string classification;

            try
            {
                classification = await _ollamaService.ClassifyAsync(
                    results[i].Title,
                    results[i].Snippet);
            }
            catch (Exception)
            {
                classification = "UNCERTAIN";
            }

            results[i] = results[i] with
            {
                AiClassification = classification
            };
        }

        return results;
    }

    private static bool IsKnownOfficialPortal(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) ||
            !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        string[] officialDomains =
        {
        "eprocure.gov.in",
        "etenders.gov.in",
        "tenders.go.ke"
    };

        return officialDomains.Any(domain =>
            uri.Host.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
            uri.Host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase));
    }

    public static object GetPortalDomainTestResults()
    {
        string[] testUrls =
        {
        "https://eprocure.gov.in/example",
        "https://sub.eprocure.gov.in/example",
        "https://eprocure.gov.in.fake.com/example",
        "http://eprocure.gov.in/example",
        "https://example.com/tender",
        "not-a-valid-url"
    };

        return testUrls.Select(url => new
        {
            Url = url,
            IsKnownOfficialPortal = IsKnownOfficialPortal(url)
        }).ToList();
    }

private static bool IsTenderListingPage(string url)
{
    if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        return false;

    string[] listingDomains =
    {
        "tendersinfo.com",
        "tendernews.com"
    };

    return listingDomains.Any(domain =>
        uri.Host.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
        uri.Host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase));
}

public static object GetAggregatorTestResults()
{
    string[] urls =
    {
        "https://tendersinfo.com/global-thermal-power-plant-tenders.php",
        "https://tendernews.com/tenders/latest-tender/epc-of-captive-power-plants.html",
        "https://eprocure.gov.in/epublish/app",
        "https://example.com/tender"
    };

    return urls.Select(url => new
    {
        Url = url,
        IsTenderAggregator = IsTenderListingPage(url)
    }).ToList();
}


}

public record TenderSearchResult(
    string Title,
    string Link,
    string Snippet,
     int RelevanceScore = 0,
      string VerificationStatus = "Not Verified",
       string? AiClassification = null,
         string? IssuingAuthority = null,
    DateOnly? SubmissionDeadline = null,
    string? Country = null,
    string? OfficialTenderUrl = null,
    bool IsKnownOfficialPortalLink = false,
    bool IsTenderAggregator = false
       );