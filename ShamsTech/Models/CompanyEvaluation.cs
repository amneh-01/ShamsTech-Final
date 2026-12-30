using System.ComponentModel.DataAnnotations;

namespace ShamsTech.Models;

public class CompanyEvaluation
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int CompanyId { get; set; }
    public int RequestId { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [StringLength(2000)]
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; }

    public CustomerProfile Customer { get; set; } = null!;
    public EnergyCompanyProfile Company { get; set; } = null!;
    public ServiceRequest Request { get; set; } = null!;
}
