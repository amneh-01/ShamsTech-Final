namespace ShamsTech.Models;
public class WeatherRecord
{
    public int Id { get; set; }

    public string Governorate { get; set; } = null!;

    // Weather data from Open-Meteo
    public decimal? Temperature { get; set; }
    public decimal? Humidity { get; set; }
    public decimal? WindSpeed { get; set; }
    public decimal? CloudCover { get; set; }
    public decimal? Precipitation { get; set; }

    // Air quality data
    public decimal? PM10 { get; set; }
    public decimal? PM25 { get; set; }

    // AI analysis
    public string? DustLevel { get; set; }
    public string? WeatherDescription { get; set; }
    public string? SolarImpact { get; set; }
    public string? CleaningRecommendation { get; set; }

    public DateTime RecordedAt { get; set; }
}