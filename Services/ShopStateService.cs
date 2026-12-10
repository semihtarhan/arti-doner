using ArtiDoner.Data;
using ArtiDoner.Models;
using ArtiDoner.Models.Enums;
using ArtiDoner.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ArtiDoner.Services;

public sealed record ShopState(
    DonerStatus DonerStatus,
    CrowdStatus CrowdStatus,
    DateTime UpdatedAt,
    bool IsOpenNow,
    string? ClosedReason,
    bool ReservationsAllowed,
    bool HoursEnforced)
{
    public bool OrdersClosed => ClosedReason is not null;

    public bool ClosedByDoner => DonerStatus == DonerStatus.Tukendi;
}

/// <summary>
/// Dükkanın o anki açık/kapalı durumunu tek yerden belirler:
/// döner tükendiyse veya çalışma saatleri dışındaysa siparişler kapalıdır.
/// </summary>
public sealed class ShopStateService(
    DonerDbContext db,
    IOptions<ShopOptions> shopOptions)
{
    private readonly ShopOptions _options = shopOptions.Value;

    public async Task<ShopState> GetAsync(CancellationToken cancellationToken = default)
    {
        var status = await db.ShopStatuses
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var doner = status?.DonerStatus ?? DonerStatus.Bol;
        var crowd = status?.CrowdStatus ?? CrowdStatus.Sakin;
        var updatedAt = status?.UpdatedAt ?? DateTime.UtcNow;

        var now = ShopHours.UtcNow;
        var isOpenNow = ShopHours.IsOpenAt(now);

        // Test/geliştirme ortamında saat kuralı kapalıysa rezervasyon da serbesttir.
        var reservationsAllowed = !_options.EnforceHours || ShopHours.IsReservationAllowedAt(now);

        string? closedReason = null;

        if (doner == DonerStatus.Tukendi)
        {
            closedReason = "Döner tükendi, siparişler geçici olarak kapalı.";
        }
        else if (_options.EnforceHours && !isOpenNow)
        {
            closedReason = $"Çalışma saatlerimiz dışındayız. Bugün: {ShopHours.TodayHoursText(now)}.";
        }

        return new ShopState(
            doner,
            crowd,
            updatedAt,
            isOpenNow,
            closedReason,
            reservationsAllowed,
            _options.EnforceHours);
    }
}
