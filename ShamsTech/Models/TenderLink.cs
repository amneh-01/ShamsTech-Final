namespace ShamsTech.Models;
public class TenderLink
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public string? TenderType { get; set; }
    public string ExternalURL { get; set; } = null!;
    public DateTime? ClosingDate { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}