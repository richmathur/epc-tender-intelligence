
using Microsoft.AspNetCore.Mvc;
using TenderApi.Models;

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
}
