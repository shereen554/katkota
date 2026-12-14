using Ecommerce.Application.Orders;

namespace Ecommerce.API;

/// <summary>
/// Every 15 minutes, notifies each late Company part once (its Company's users and all Admins, in-app).
/// Errors are logged and retried on the next run.
/// </summary>
public sealed class LateOrderPartsMonitor(IServiceScopeFactory scopes, ILogger<LateOrderPartsMonitor> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var count = await scope.ServiceProvider.GetRequiredService<AdminOrdersService>().NotifyLatePartsAsync(stoppingToken);
                if (count > 0) logger.LogInformation("Notified {Count} late order parts.", count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception e) { logger.LogError(e, "Late order parts check failed."); }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
