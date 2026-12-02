using ShamsTech.Models;
namespace ShamsTech.Models.Lookups;
public class JobType
{
 public int Id {get;set;}
 public string Name {get;set;}=null!;
 public ICollection<JobPost> JobPosts {get;set;}=new List<JobPost>();
}