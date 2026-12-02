using ShamsTech.Models;
namespace ShamsTech.Models.Lookups;
public class OfferStatus
{
 public int Id {get;set;}
 public string Name {get;set;}=null!;
 public ICollection<ServiceOffer> ServiceOffers {get;set;}=new List<ServiceOffer>();
}