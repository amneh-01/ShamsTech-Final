namespace ShamsTech.Models;
public class WeatherRecord
{
    public int Id { get; set; }
    public string Governorate { get; set; } = null!;
    public decimal? Temperature { get; set; }
    public string? DustLevel { get; set; }
    public string? WeatherDescription { get; set; }
    public string? CleaningRecommendation { get; set; }
    public DateTime RecordedAt { get; set; }
}