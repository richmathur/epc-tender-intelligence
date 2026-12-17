
using Microsoft.AspNetCore.Mvc;
using TenderApi.Models;
using TenderApi.Services;

namespace TenderApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TendersController : ControllerBase
{
    private bool IsDevelopment => HttpContext.RequestServices.GetService<IWebHostEnvironment>()?.IsDevelopment() ?? false;
    [HttpGet]
    public ActionResult<List<Tender>> GetTenders()
    {
        if (!IsDevelopment)
        {
            return NotFound();
        }
        var tenders = new List<Tender>
        {
            new Tender
            {
                Id = 1,
                Title = "Road Construction Project",
                Department = "Public Works Department",
                State = "Maharashtra",
                Deadline = new DateOnly(2027, 1, 15)
            },
            new Tender
            {
                Id = 2,
                Title = "IT Equipment Supply",
                Department = "Education Department",
                State = "Gujarat",
                Deadline = new DateOnly(2027, 2, 10)
            },
            new Tender
            {
                Id = 3,
                Title = "Solar Panel Installation",
                Department = "Energy Department",
                State = "Rajasthan",
                Deadline = new DateOnly(2027, 2, 20)
            }
        };

        return Ok(tenders);
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchTenders(
        [FromQuery] string keyword,
        [FromServices] TenderSearchService searchService,
        [FromQuery] string industry = "")
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return BadRequest("Please enter a search keyword.");
        }

        try
        {
            var results = await searchService.SearchAsync(keyword, industry);
            return Ok(results);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Tender search failed: {ex.Message}");
            return StatusCode(502, "Unable to fetch tender search results.");
        }
    }

    [HttpGet("test-search")]
    public async Task<IActionResult> TestSearch(
        [FromServices] TenderSearchService searchService, [FromQuery] string industry = "")
    {
        if (!IsDevelopment)
            return NotFound();
        var results = await searchService.GetSampleResultsAsync();
        return Ok(results);
    }

    [HttpGet("test-ai")]
    public async Task<IActionResult> TestAi(
        [FromServices] TenderApi.Services.OllamaService ollamaService)
    {
        if (!IsDevelopment)
            return NotFound();
        var result = await ollamaService.ClassifyAsync(
            "Future of Coal Power Plants in India - Industry News",
    "This article discusses energy trends and the future of coal power generation."
        );

        return Ok(new
        {
            title = "Future of Coal Power Plants in India - Industry News",
            aiClassification = result
        });
    }

    [HttpGet("test-offline-search")]
    public async Task<IActionResult> TestOfflineSearch(
        [FromServices] TenderApi.Services.TenderSearchService searchService)
    {
        if (!IsDevelopment)
            return NotFound();

        var results = await searchService.SearchOfflineAsync();
        return Ok(results);
    }

    [HttpGet("test-ai-results")]
    public async Task<IActionResult> TestAiResults(
        [FromServices] TenderApi.Services.TenderSearchService searchService,
        [FromServices] TenderApi.Services.OllamaService ollamaService)
    {
        if (!IsDevelopment)
            return NotFound();

        var results = await searchService.GetSampleResultsAsync(
            minScore: 0);

        var classifiedResults = new List<object>();

        foreach (var tender in results.OrderByDescending(r => r.RelevanceScore)
        .Take(10))
        {
            var classification = await ollamaService.ClassifyAsync(
                tender.Title,
                tender.Snippet);

            classifiedResults.Add(new
            {
                tender.Title,
                tender.Link,
                tender.RelevanceScore,
                AiClassification = classification
            });
        }

        return Ok(classifiedResults);
    }

    [HttpGet("test-portal-domains")]
    public IActionResult TestPortalDomains()
    {
        if (!IsDevelopment)
            return NotFound();
        var results =
            TenderApi.Services.TenderSearchService.GetPortalDomainTestResults();

        return Ok(results);
    }

    [HttpGet("test-aggregators")]
    public IActionResult TestAggregators()
    {
        if (!IsDevelopment)
            return NotFound();
        var results =
            TenderApi.Services.TenderSearchService.GetAggregatorTestResults();

        return Ok(results);
    }



}
