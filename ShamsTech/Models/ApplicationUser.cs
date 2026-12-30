using Microsoft.AspNetCore.Identity;
namespace ShamsTech.Models;
public class ApplicationUser : IdentityUser
{
 public CustomerProfile? CustomerProfile {get;set;}
 public Company? Company { get; set; }
 public ICollection<Company> ApprovedCompanies {get;set;}=new List<Company>();
 public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
