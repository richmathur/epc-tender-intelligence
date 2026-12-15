
namespace TenderApi.Models;

public class Tender
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public DateOnly Deadline { get; set; }
}
