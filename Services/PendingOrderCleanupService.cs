using ArtiDoner.Data;
using ArtiDoner.Models.Enums;

using Microsoft.EntityFrameworkCore;

namespace ArtiDoner.Services;

/// <summary>
/// Doğrulanmamış (PendingVerification) siparişleri temizler:
/// 2 saatten sonra iptal edilir, 24 saatten sonra kişisel verileriyle birlikte silinir.
/// </summary>
public sealed class PendingOrderCleanupService(
    IServiceScopeFactory scopeFactory,
    ILogger<PendingOrderCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                await CleanupAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Bekleyen sipariş temizliği başarısız oldu.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task CleanupAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DonerDbContext>();
        var now = DateTime.UtcNow;

        var cancelled = await db.PickupOrders
            .Where(x => x.Status == OrderStatus.PendingVerification && x.CreatedAt < now.AddHours(-2))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, OrderStatus.Cancelled), cancellationToken);

        var deleted = await db.PickupOrders
            .Where(x => x.Status == OrderStatus.Cancelled && !x.IsEmailVerified && x.CreatedAt < now.AddHours(-24))
            .ExecuteDeleteAsync(cancellationToken);

        if (cancelled > 0 || deleted > 0)
        {
            logger.LogInformation("Bekleyen sipariş temizliği: {Cancelled} iptal, {Deleted} silindi.", cancelled, deleted);
        }
    }
}
