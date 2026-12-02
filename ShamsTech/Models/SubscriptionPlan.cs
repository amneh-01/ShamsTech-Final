namespace ShamsTech.Models;
public class SubscriptionPlan
{
    public int Id { get; set; }
    public string PlanName { get; set; } = null!;
    public int DurationMonths { get; set; }
    public decimal Price { get; set; }
    public ICollection<CompanySubscription> CompanySubscriptions { get; set; } = new List<CompanySubscription>();
}