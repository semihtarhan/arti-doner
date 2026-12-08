using ArtiDoner.Data;
using ArtiDoner.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ArtiDoner.Services;

/// <summary>
/// KVKK saklama süresi: doğrulanmış siparişlerde kişisel verileri (ad, e-posta, not)
/// belirlenen gün sayısından sonra anonim hale getirir. Sipariş, tutar ve içerik
/// istatistik amacıyla kalır; kişiyle ilişkilendirilemez.
/// </summary>
public sealed class PersonalDataRetentionService(
    IServiceScopeFactory scopeFactory,
    IOptions<RetentionOptions> options,
    ILogger<PersonalDataRetentionService> logger) : BackgroundService
{
    private const string AnonymizedName = "Anonim Müşteri";

    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                await AnonymizeAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "KVKK saklama süresi temizliği başarısız oldu.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task AnonymizeAsync(CancellationToken cancellationToken)
    {
        var days = Math.Max(1, options.Value.PersonalDataDays);
        var cutoff = DateTime.UtcNow.AddDays(-days);

        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DonerDbContext>();

        var expired = await db.PickupOrders
            .Where(x => x.IsEmailVerified
                        && x.AnonymizedAt == null
                        && x.CreatedAt < cutoff)
            .ToListAsync(cancellationToken);

        if (expired.Count == 0)
        {
            return;
        }

        foreach (var order in expired)
        {
            order.CustomerName = AnonymizedName;
            order.CustomerEmail = $"anonim-{order.Id}@anonim.local";
            order.CustomerNote = null;
            order.AnonymizedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "KVKK saklama süresi doldu: {Count} siparişin kişisel verisi anonimleştirildi ({Days} gün).",
            expired.Count,
            days);
    }
}
