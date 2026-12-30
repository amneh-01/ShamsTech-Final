namespace ShamsTech.Models;

public class ServiceTrackingHistory
{
    public int Id { get; set; }
    public int ServiceTrackingId { get; set; }
    public int? OldStatusId { get; set; }
    public int NewStatusId { get; set; }
    public string? UpdatedByUserId { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ServiceTracking ServiceTracking { get; set; } = null!;
    public ShamsTech.Models.Lookups.TrackingStatus NewStatus { get; set; } = null!;
    public ApplicationUser? UpdatedByUser { get; set; }
}
