namespace ShamsTech.Models;

public class TrackingStep
{
    public int Id { get; set; }
    public int RequestTypeId { get; set; }
    public int StepOrder { get; set; }
    public int Version { get; set; } = 1;
    public string StepName { get; set; } = null!;
    public bool IsActive { get; set; } = true;

    public ShamsTech.Models.Lookups.RequestType RequestType { get; set; } = null!;
    public ICollection<ServiceTracking> ServiceTrackings { get; set; } = new List<ServiceTracking>();
}
