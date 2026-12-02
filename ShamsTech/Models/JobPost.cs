using ShamsTech.Models.Lookups;
namespace ShamsTech.Models;
public class JobPost
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string Title { get; set; } = null!;
    public string? Department { get; set; }
    public int JobTypeId { get; set; }
    public string? Governorate { get; set; }
    public decimal? Salary { get; set; }
    public string ContactEmail { get; set; } = null!;
    public string? Description { get; set; }
    public string? Requirements { get; set; }
    public DateTime CreatedAt { get; set; }
    public EnergyCompanyProfile Company { get; set; } = null!;
    public JobType JobType { get; set; } = null!;
}