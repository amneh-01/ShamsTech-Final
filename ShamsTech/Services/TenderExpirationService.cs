using Microsoft.EntityFrameworkCore;
using ShamsTech.Data;

namespace ShamsTech.Services;

public class TenderExpirationService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TenderExpirationService> _logger;

    public TenderExpirationService(
        IServiceScopeFactory scopeFactory,
        ILogger<TenderExpirationService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromMinutes(1));

        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                var now = DateTime.Now;

                var expiredTenders = await context.TenderLinks
                    .Where(t => t.IsActive &&
                                t.ClosingDate.HasValue &&
                                t.ClosingDate.Value <= now)
                    .ToListAsync(stoppingToken);

                foreach (var tender in expiredTenders)
                {
                    tender.IsActive = false;
                }

                if (expiredTenders.Count > 0)
                {
                    await context.SaveChangesAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error closing expired tenders.");
            }

        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
