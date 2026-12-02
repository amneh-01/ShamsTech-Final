namespace ShamsTech.Models;
public class EnergyCompanyProfile
{
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public ICollection<ServiceOffer> ServiceOffers { get; set; } = new List<ServiceOffer>();
    public ICollection<JobPost> JobPosts { get; set; } = new List<JobPost>();
    public ICollection<CompanySubscription> CompanySubscriptions { get; set; } = new List<CompanySubscription>();
}