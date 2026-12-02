using ShamsTech.Models;
namespace ShamsTech.Models.Lookups;
public class SubscriptionStatus
{
 public int Id {get;set;}
 public string Name {get;set;}=null!;
 public ICollection<CompanySubscription> CompanySubscriptions {get;set;}=new List<CompanySubscription>();
}