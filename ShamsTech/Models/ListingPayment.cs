using ShamsTech.Models.Lookups;
namespace ShamsTech.Models;
public class ListingPayment
{
    public int Id { get; set; }
    public int ListingId { get; set; }
    public decimal Amount { get; set; }
    public int PaymentStatusId { get; set; } = 1;
    public string? PayPalOrderId { get; set; }
    public DateTime? PaymentDate { get; set; }
    public UsedListing Listing { get; set; } = null!;
    public PaymentStatus PaymentStatus { get; set; } = null!;
}