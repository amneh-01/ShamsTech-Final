using ShamsTech.Models.Lookups;
namespace ShamsTech.Models;
public class ServiceTracking
{
    public int Id { get; set; }
    public int OfferId { get; set; }
    public int StepOrder { get; set; }
    public int? TrackingStepId { get; set; }
    public int StatusId { get; set; } = 1;
    public DateTime UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public ServiceOffer Offer { get; set; } = null!;
    public TrackingStep? TrackingStep { get; set; }
    public TrackingStatus Status { get; set; } = null!;

    public ICollection<ServiceTrackingHistory> History { get; set; } = new List<ServiceTrackingHistory>();
}