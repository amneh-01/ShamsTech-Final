using ShamsTech.Models.Lookups;
namespace ShamsTech.Models;
public class ServiceOffer
{
    public int Id { get; set; }
    public int RequestId { get; set; }
    public int CompanyId { get; set; }
    public string? FileOffer { get; set; }
    public decimal? Price { get; set; }
    public int? ExecutionDays { get; set; }
    public DateTime? AvailableDate { get; set; }
    public string? Notes { get; set; }
    public int StatusId { get; set; } = 1;
    public bool IsHiddenFromCompanyHistory { get; set; } = false;
    public DateTime CreatedAt { get; set; }
    public ServiceRequest Request { get; set; } = null!;
    public EnergyCompanyProfile Company { get; set; } = null!;
    public OfferStatus Status { get; set; } = null!;
    public ICollection<ServiceTracking> TrackingSteps { get; set; } = new List<ServiceTracking>();
}