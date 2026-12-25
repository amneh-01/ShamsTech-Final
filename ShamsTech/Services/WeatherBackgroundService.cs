
using ShamsTech.Data;

namespace ShamsTech.Services
{
    public class WeatherBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<WeatherBackgroundService> _logger;

        private readonly TimeZoneInfo _jordanTimeZone;

        private readonly List<(string Name, double Lat, double Lon)> _governorates =
            new()
            {
                ("Amman", 31.95, 35.91),
                ("Irbid", 32.55, 35.85),
                ("Zarqa", 32.07, 36.09),
                ("Balqa", 32.04, 35.73),
                ("Madaba", 31.72, 35.79),
                ("Karak", 31.18, 35.70),
                ("Tafileh", 30.84, 35.60),
                ("Maan", 30.19, 35.73),
                ("Aqaba", 29.53, 35.01),
                ("Jerash", 32.28, 35.90),
                ("Ajloun", 32.33, 35.75),
                ("Mafraq", 32.34, 36.21)
            };

        public WeatherBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<WeatherBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;

            _jordanTimeZone = GetJordanTimeZone();
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                // Update all governorates immediately when the application starts
                await UpdateAllReportsAsync(stoppingToken);

                // Wait 4 hours before the next update
                try
                {
                    _logger.LogInformation(
                        "Next weather update will start after 4 hours.");

                    await Task.Delay(
                        TimeSpan.FromHours(4),
                        stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private async Task UpdateAllReportsAsync(
            CancellationToken stoppingToken)
        {
            foreach (var governorate in _governorates)
            {
                if (stoppingToken.IsCancellationRequested)
                    break;

                try
                {
                    using var scope = _scopeFactory.CreateScope();

                    var weatherService = scope.ServiceProvider
                        .GetRequiredService<WeatherService>();

                    await weatherService.GenerateAndSaveAnalysisAsync(
                        governorate.Name,
                        governorate.Lat,
                        governorate.Lon);

                    _logger.LogInformation(
                        "Weather report updated successfully for {Governorate} at {Time}",
                        governorate.Name,
                        TimeZoneInfo.ConvertTimeFromUtc(
                            DateTime.UtcNow,
                            _jordanTimeZone));
                }
                catch (Exception ex)
                    when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogError(
                        ex,
                        "Failed to update weather for {Governorate}.",
                        governorate.Name);
                }
            }
        }

        private static TimeZoneInfo GetJordanTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(
                    "Jordan Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById(
                    "Asia/Amman");
            }
        }
    }
}
