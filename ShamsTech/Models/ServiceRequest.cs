using ShamsTech.Models.Lookups;
namespace ShamsTech.Models;
public class ServiceRequest
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int RequestTypeId { get; set; }
    public string? Description { get; set; }
    public string Governorate { get; set; } = null!;
    public string ContactPhone { get; set; } = null!;
    public int StatusId { get; set; } = 1;
    public bool IsHiddenFromHistory { get; set; } = false;
    public DateTime CreatedAt { get; set; }
    public CustomerProfile Customer { get; set; } = null!;
    public RequestType RequestType { get; set; } = null!;
    public ServiceRequestStatus Status { get; set; } = null!;
    public RequestAttachment? Attachment { get; set; }
    public ICollection<ServiceOffer> Offers { get; set; } = new List<ServiceOffer>();
}