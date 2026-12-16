
using Microsoft.AspNetCore.Mvc;
using TenderApi.Models;
using TenderApi.Services;
namespace TenderApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TendersController : ControllerBase
{
    [HttpGet]
    public ActionResult<List<Tender>> GetTenders()
    {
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
        [FromServices] TenderSearchService searchService)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return BadRequest("Please enter a search keyword.");
        }

        try
        {
            var results = await searchService.SearchAsync(keyword);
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
        [FromServices] TenderSearchService searchService)
    {
        var results = await searchService.GetSampleResultsAsync();
        return Ok(results);
    }


}
