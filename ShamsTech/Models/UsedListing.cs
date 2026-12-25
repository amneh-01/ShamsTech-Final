using ShamsTech.Models.Lookups;
namespace ShamsTech.Models;
public class UsedListing
{
    public int Id { get; set; }
    public int? CustomerId { get; set; }
    public int? CompanyId { get; set; }
    public string ItemName { get; set; } = null!;
    public string Governorate { get; set; } = null!;
    public string ContactPhone { get; set; } = null!;
    public decimal Price { get; set; }
    public int ItemConditionId { get; set; }
    public string? UsagePeriod { get; set; }
    public string? Description { get; set; }
    public bool HasWarranty { get; set; }
    public bool IsFreeListing { get; set; }
    public bool IsHiddenFromCompanyHistory { get; set; } = false;
    public decimal CommissionAmount { get; set; }
    public int StatusId { get; set; } = 1;
    public DateTime CreatedAt { get; set; }
    public CustomerProfile? Customer { get; set; }
    public Company? Company { get; set; }
    public ItemCondition ItemCondition { get; set; } = null!;
    public ListingStatus Status { get; set; } = null!;
    public ICollection<UsedListingImage> Images { get; set; } = new List<UsedListingImage>();
    public ICollection<ListingPayment> Payments { get; set; } = new List<ListingPayment>();
}