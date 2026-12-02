using ShamsTech.Models.Lookups;
namespace ShamsTech.Models;
public class CustomerProfile
{
    public int Id { get; set; }
    public string UserId { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string Governorate { get; set; } = null!;
    public string? Address { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public ICollection<ServiceRequest> ServiceRequests { get; set; } = new List<ServiceRequest>();
    public ICollection<UsedListing> UsedListings { get; set; } = new List<UsedListing>();
    public ICollection<AIDiagnosticSession> AIDiagnosticSessions { get; set; } = new List<AIDiagnosticSession>();
}