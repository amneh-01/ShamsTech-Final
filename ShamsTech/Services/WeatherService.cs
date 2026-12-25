
using System.Net.Http.Json;
using System.Text.Json;
using ShamsTech.Data;
using ShamsTech.Models;
using Microsoft.EntityFrameworkCore;

namespace ShamsTech.Services
{
    public class WeatherService
    {
        private readonly HttpClient _httpClient;
        private readonly OllamaService _ollamaService;
        private readonly ApplicationDbContext _context;

        public WeatherService(
            HttpClient httpClient,
            OllamaService ollamaService,
            ApplicationDbContext context)
        {
            _httpClient = httpClient;
            _ollamaService = ollamaService;
            _context = context;
        }

        public async Task<JsonDocument> GetWeatherAsync(
            double latitude,
            double longitude)
        {
            var url =
                $"https://api.open-meteo.com/v1/forecast" +
                $"?latitude={latitude}&longitude={longitude}" +
                "&current=temperature_2m,relative_humidity_2m," +
                "apparent_temperature,is_day,precipitation," +
                "rain,cloud_cover,wind_speed_10m,wind_direction_10m";

            return await _httpClient.GetFromJsonAsync<JsonDocument>(url)
                ?? throw new Exception("Failed to get weather data.");
        }

        public async Task<JsonDocument> GetAirQualityAsync(
            double latitude,
            double longitude)
        {
            var url =
                $"https://air-quality-api.open-meteo.com/v1/air-quality" +
                $"?latitude={latitude}&longitude={longitude}" +
                "&current=pm10,pm2_5,european_aqi";

            return await _httpClient.GetFromJsonAsync<JsonDocument>(url)
                ?? throw new Exception("Failed to get air quality data.");
        }


        public async Task<WeatherRecord> GenerateAndSaveAnalysisAsync(
            string governorate,
            double latitude,
            double longitude)
        {
            // 1. Get weather and air quality data
            var weatherTask = GetWeatherAsync(latitude, longitude);
            var airQualityTask = GetAirQualityAsync(latitude, longitude);

            await Task.WhenAll(weatherTask, airQualityTask);

            using var weather = await weatherTask;
            using var airQuality = await airQualityTask;

            var currentWeather =
                weather.RootElement.GetProperty("current");

            var currentAirQuality =
                airQuality.RootElement.GetProperty("current");

            // 2. Combine API data
            var weatherData = new
            {
                Weather = weather.RootElement.Clone(),
                AirQuality = airQuality.RootElement.Clone()
            };

            // 3. Send data to AI
            var aiResponse =
                await _ollamaService.AnalyzeWeatherAsync(weatherData);

            using var aiDocument = JsonDocument.Parse(aiResponse);
            var aiResult = aiDocument.RootElement;

            // 4. Get Jordan current date
            var jordanTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows()
                    ? "Jordan Standard Time"
                    : "Asia/Amman");

            var jordanNow = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, jordanTimeZone);

            var today = jordanNow.Date;

            // 5. Find today's record for this governorate
            var record = await _context.WeatherRecords
                .FirstOrDefaultAsync(w =>
                    w.Governorate == governorate &&
                    w.RecordedAt >= today.ToUniversalTime() &&
                    w.RecordedAt < today.AddDays(1).ToUniversalTime());

            // 6. Insert or Update
            if (record == null)
            {
                record = new WeatherRecord
                {
                    Governorate = governorate
                };

                _context.WeatherRecords.Add(record);
            }

            record.Temperature =
                ReadDecimal(currentWeather, "temperature_2m");

            record.Humidity =
                ReadDecimal(currentWeather, "relative_humidity_2m");

            record.WindSpeed =
                ReadDecimal(currentWeather, "wind_speed_10m");

            record.CloudCover =
                ReadDecimal(currentWeather, "cloud_cover");

            record.Precipitation =
                ReadDecimal(currentWeather, "precipitation");

            record.PM10 =
                ReadDecimal(currentAirQuality, "pm10");

            record.PM25 =
                ReadDecimal(currentAirQuality, "pm2_5");

            record.WeatherDescription =
                ReadString(aiResult, "weatherSummary");

            record.SolarImpact =
                ReadString(aiResult, "solarImpact");

            record.CleaningRecommendation =
                ReadString(aiResult, "recommendation");

            record.RecordedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return record;
        }



        public async Task<WeatherRecord?> ReanalyzeExistingRecordAsync(int id)
        {
            var record = await _context.WeatherRecords
                .FirstOrDefaultAsync(w => w.Id == id);

            if (record == null)
                return null;

            var weatherData = new
            {
                Temperature = record.Temperature,
                Humidity = record.Humidity,
                WindSpeed = record.WindSpeed,
                CloudCover = record.CloudCover,
                Precipitation = record.Precipitation,
                PM10 = record.PM10,
                PM25 = record.PM25,
                Governorate = record.Governorate
            };

            var aiResponse =
                await _ollamaService.AnalyzeWeatherAsync(weatherData);

            using var aiDocument = JsonDocument.Parse(aiResponse);
            var aiResult = aiDocument.RootElement;

            record.WeatherDescription =
                ReadString(aiResult, "weatherSummary");

            record.SolarImpact =
                ReadString(aiResult, "solarImpact");

            record.CleaningRecommendation =
                ReadString(aiResult, "recommendation");

            record.RecordedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return record;
        }


        private static decimal? ReadDecimal(
            JsonElement element,
            string propertyName)
        {
            if (element.TryGetProperty(propertyName, out var property)
                && property.ValueKind == JsonValueKind.Number
                && property.TryGetDecimal(out var value))
            {
                return value;
            }

            return null;
        }

        private static string? ReadString(
            JsonElement element,
            string propertyName)
        {
            if (element.TryGetProperty(propertyName, out var property)
                && property.ValueKind == JsonValueKind.String)
            {
                return property.GetString();
            }

            return null;
        }
    }
}
