using ShamsTech.Models.Lookups;
namespace ShamsTech.Models;
public class AIDiagnosticSession
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string ImagePath { get; set; } = null!;
    public string? AnalysisResult { get; set; }
    public int? RecommendServiceTypeId { get; set; }
    public DateTime CreatedAt { get; set; }
    public CustomerProfile Customer { get; set; } = null!;
    public RequestType? RecommendServiceType { get; set; }
}