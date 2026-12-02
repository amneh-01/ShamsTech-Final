using ShamsTech.Models;
namespace ShamsTech.Models.Lookups;
public class ItemCondition
{
 public int Id {get;set;}
 public string Name {get;set;}=null!;
 public ICollection<UsedListing> UsedListings {get;set;}=new List<UsedListing>();
}