namespace ShamsTech.Models;
public class RequestAttachment
{
    public int Id { get; set; }
    public int RequestId { get; set; }
    public string? RoofType { get; set; }
    public string? SystemType { get; set; }
    public decimal? RoofArea { get; set; }
    public string? RoofImage { get; set; }
    public string? ElectricityBillImage { get; set; }
    public string? FaultDescription { get; set; }
    public string? IssueImage { get; set; }
    public int? NumberOfPanels { get; set; }
    public decimal? PanelCapacity { get; set; }
    public string? PanelsImage { get; set; }
    public string? Category { get; set; }
    public string? Details { get; set; }
    public string? OtherFile { get; set; }
    public DateTime CreatedAt { get; set; }
    public ServiceRequest Request { get; set; } = null!;
}