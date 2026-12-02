using ShamsTech.Models;
namespace ShamsTech.Models.Lookups;
public class TrackingStatus
{
 public int Id {get;set;}
 public string Name {get;set;}=null!;
 public ICollection<ServiceTracking> ServiceTrackings {get;set;}=new List<ServiceTracking>();
}