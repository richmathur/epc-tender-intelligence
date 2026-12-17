
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace TenderApi.Services;

public class OllamaService
{
    private readonly HttpClient _httpClient;

    public OllamaService(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri("http://localhost:11434");
        _httpClient.Timeout = TimeSpan.FromMinutes(2);
    }

    public async Task<string> ClassifyAsync(string title, string snippet)
    {
        var prompt = $"""
            You are an EPC tender classification assistant.
            Classify the following result as TENDER, NEWS, or UNCERTAIN.

            TENDER: Explicit tender notice, invitation for bids, or RFP.
            NEWS: General news or informational articles.
            UNCERTAIN: Insufficient evidence.

            Reply with exactly one label.

            Title: {title}
            Snippet: {snippet}
            """;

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

    private sealed class OllamaResponse
    {
        [JsonPropertyName("response")]
        public string? Response { get; set; }
    }
}
