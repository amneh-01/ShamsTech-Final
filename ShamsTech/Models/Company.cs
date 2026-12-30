using ShamsTech.Models.Lookups;
namespace ShamsTech.Models;
public class Company
{
    public int Id { get; set; }
    public string UserId { get; set; } = null!;
    public string CompanyName { get; set; } = null!;
    public string RegistrationNumber { get; set; } = null!;
    public string LicenseFile { get; set; } = null!;
    public string? Description { get; set; }
    public int StatusId { get; set; } = 1;
    public DateTime? ApprovedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public ApplicationUser? Approver { get; set; }
    public CompanyStatus Status { get; set; } = null!;
    public EnergyCompanyProfile? EnergyCompanyProfile { get; set; }
    public SupplierProfile? SupplierProfile { get; set; }
    public ICollection<CompanySubscription> CompanySubscriptions
    { get; set; } = new List<CompanySubscription>();
}