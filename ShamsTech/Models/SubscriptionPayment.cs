using ShamsTech.Models.Lookups;
namespace ShamsTech.Models;
public class SubscriptionPayment
{
    public int Id { get; set; }
    public int SubscriptionId { get; set; }
    public decimal Amount { get; set; }
    public int PaymentStatusId { get; set; } = 1;
    public DateTime? PaymentDate { get; set; }
    public string? PayPalOrderId { get; set; }
    public CompanySubscription Subscription { get; set; } = null!;
    public PaymentStatus PaymentStatus { get; set; } = null!;
}