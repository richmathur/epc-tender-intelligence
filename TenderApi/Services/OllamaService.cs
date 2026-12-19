
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace TenderApi.Services;

public class OllamaService
{
    private readonly HttpClient _httpClient;
    private readonly string? _groqApiKey;
    private readonly string? _groqModel;
    private readonly bool _isProduction;
    public OllamaService(
    HttpClient httpClient,
    IWebHostEnvironment environment)
    {
        _httpClient = httpClient;

        _groqApiKey =
            Environment.GetEnvironmentVariable("GROQ_API_KEY");

        _groqModel =
            Environment.GetEnvironmentVariable("GROQ_MODEL");

        _isProduction = environment.IsProduction();

        _httpClient.BaseAddress =
            new Uri("http://localhost:11434");

        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    public async Task<string> ClassifyAsync(string title, string snippet)
    {
        var text = $"{title} {snippet}".ToLowerInvariant();


        string[] negativeSignals =
        {
    "no invitation for bids",
    "no procurement notice",
    "no bids are invited",
    "not a tender notice",
    "no tender has been issued"
};

        if (negativeSignals.Any(text.Contains))
        {
            return "NEWS";
        }

        string[] tenderSignals =
{
    "invitation for bids",
    "invitation to tender",
    "request for proposal",
    "inviting bids",
    "official tender notice"
};
        if (tenderSignals.Any(text.Contains))
        {
            return "TENDER";
        }

        string[] newsSignals =
        {
    "industry news",
    "news article",
    "news coverage",
    "market outlook",
    "educational article",
    "informational guide",
    "best practices",
    "policy changes",
};

        if (newsSignals.Any(text.Contains))
        {
            return "NEWS";
        }
        var prompt = $"""
    You are an EPC tender search result classifier.

    Classify the result using ONLY the provided title and snippet.

    Labels:
    TENDER = An explicit tender notice, invitation for bids,
    request for proposal, or invitation to tender.

    NEWS = An informational article, industry news,
    market analysis, policy update, or educational guide.

    UNCERTAIN = A project announcement or description where
    it is unclear whether bidding is open or a tender exists.

    Important rules:
    - A project being announced does NOT mean a tender exists.
    - Do not assume that all construction projects are tenders.
    - If there is no clear invitation for bids and the text
      is not clearly an informational article, use UNCERTAIN.
    - Do not invent details.

    Reply with exactly one word:
    TENDER, NEWS, or UNCERTAIN.

    Title: {title}
    Snippet: {snippet}
    """;
        if (_isProduction)
        {
            return await ClassifyWithGroqAsync(prompt);
        }
        var request = new
        {
            model = "qwen2.5:1.5b",
            prompt,
            stream = false,
            options = new { temperature = 0 }
        };

        var response = await _httpClient.PostAsJsonAsync(
            "/api/generate", request);

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<OllamaResponse>();
        var label = result?.Response?.Trim().ToUpperInvariant() ?? "";

        return label switch
        {
            "TENDER" => "TENDER",
            "NEWS" => "NEWS",
            _ => "UNCERTAIN"
        };
    }

    private async Task<string> ClassifyWithGroqAsync(
        string prompt)
    {
        if (string.IsNullOrWhiteSpace(_groqApiKey) ||
            string.IsNullOrWhiteSpace(_groqModel))
        {
            return "UNCERTAIN";
        }

        var payload = new
        {
            model = _groqModel,
            messages = new[]
            {
            new
            {
                role = "user",
                content = prompt
            }
        },
            temperature = 0,
            max_completion_tokens = 20
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "https://api.groq.com/openai/v1/chat/completions");

        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", _groqApiKey);

        request.Content = JsonContent.Create(payload);

        using var response =
            await _httpClient.SendAsync(request);

        response.EnsureSuccessStatusCode();

        using var json = System.Text.Json.JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var label = json.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString()?
            .Trim()
            .ToUpperInvariant();

        return label switch
        {
            "TENDER" => "TENDER",
            "NEWS" => "NEWS",
            _ => "UNCERTAIN"
        };
    }


    private sealed class OllamaResponse
    {
        [JsonPropertyName("response")]
        public string? Response { get; set; }
    }
}
