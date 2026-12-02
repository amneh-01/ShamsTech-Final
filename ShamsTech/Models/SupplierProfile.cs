namespace ShamsTech.Models;
public class SupplierProfile
{
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;
}