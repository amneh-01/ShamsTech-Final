using ShamsTech.Models;

namespace ShamsTech.ViewModels;

public class CompanyAccessViewModel
{
    public string CompanyName { get; set; } = "";

    public string CompanyStatus { get; set; } = "";

    public string? SubscriptionStatus { get; set; }

    public string? PaymentStatus { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public List<SubscriptionPlan> Plans { get; set; } = new();
}