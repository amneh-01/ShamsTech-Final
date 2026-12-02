using ShamsTech.Models;
namespace ShamsTech.Models.Lookups;
public class PaymentStatus
{
 public int Id {get;set;}
 public string Name {get;set;}=null!;
 public ICollection<ListingPayment> ListingPayments {get;set;}=new List<ListingPayment>();
 public ICollection<SubscriptionPayment> SubscriptionPayments {get;set;}=new List<SubscriptionPayment>();
}