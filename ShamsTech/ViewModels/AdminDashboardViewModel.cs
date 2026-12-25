using ShamsTech.Models;
namespace ShamsTech.ViewModels;
public class AdminDashboardViewModel
{
 public int PendingListings { get; set; }
 public int ActiveListings { get; set; }
 public decimal TotalRevenue { get; set; }
 public int TotalAccounts { get; set; }
 public int TotalUsers { get; set; }
 public int TotalCompanies { get; set; }
 public List<UsedListing> LatestPendingListings { get; set; } = new();
 public List<Company> Companies { get; set; } = new();
 public List<CustomerProfile> Customers { get; set; } = new();
 public List<UsedListing> Listings { get; set; } = new();
 public List<ServiceRequest> Requests { get; set; } = new();
 public List<ListingPayment> ListingPayments { get; set; } = new();
 public List<SubscriptionPayment> SubscriptionPayments { get; set; } = new();
}
