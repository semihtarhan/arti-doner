namespace ArtiDoner.Models;

/// <summary>Dükkanın çalışma saatleri ve masa rezervasyonu kuralları.</summary>
public static class ShopHours
{
    public const string TimeZoneId = "Europe/Istanbul";

    public const int MinGuests = 1;

    public const int MaxGuests = 4;

    /// <summary>Rezervasyon, kapanıştan en az bu kadar önce yapılabilir.</summary>
    public static readonly TimeSpan LastReservationBeforeClose = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Sadece geliştirme/demo için: saat kurallarını farklı bir ana göre denemek üzere
    /// Shop__NowOverrideUtc ayarıyla doldurulur. Canlıda her zaman null'dır.
    /// </summary>
    public static DateTime? UtcOverride { get; set; }

    public static DateTime UtcNow => UtcOverride ?? DateTime.UtcNow;

    private static readonly IReadOnlyDictionary<DayOfWeek, (TimeOnly Open, TimeOnly Close)> Schedule =
        new Dictionary<DayOfWeek, (TimeOnly, TimeOnly)>
        {
            [DayOfWeek.Sunday] = (new TimeOnly(11, 0), new TimeOnly(20, 0)),
            [DayOfWeek.Monday] = (new TimeOnly(11, 0), new TimeOnly(21, 0)),
            [DayOfWeek.Tuesday] = (new TimeOnly(11, 0), new TimeOnly(21, 0)),
            [DayOfWeek.Wednesday] = (new TimeOnly(11, 0), new TimeOnly(21, 0)),
            [DayOfWeek.Thursday] = (new TimeOnly(11, 0), new TimeOnly(21, 0)),
            [DayOfWeek.Friday] = (new TimeOnly(11, 0), new TimeOnly(21, 0)),
            [DayOfWeek.Saturday] = (new TimeOnly(11, 0), new TimeOnly(20, 0))
        };

    private static readonly TimeZoneInfo Zone = ResolveZone();

    public static TimeZoneInfo TimeZone => Zone;

    /// <summary>
    /// UTC zamanı dükkanın saat dilimine (Europe/Istanbul) çevirir.
    /// Sunucunun kendi saat diliminden (TZ / yerel ayar) bağımsızdır; ekranda tarih/saat
    /// gösterirken <c>ToLocalTime()</c> yerine bunu kullanın.
    /// </summary>
    public static DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    /// <summary>Dükkan saat dilimindeki şu anki yıl (footer telif yılı vb.).</summary>
    public static int CurrentYear => ToLocal(UtcNow).Year;

    /// <summary>
    /// Dükkan saat diliminde "bugün"ün başlangıcını (00:00) UTC olarak döndürür.
    /// Veritabanındaki tarihler UTC saklandığı için "bugünkü siparişler" sorguları bunu kullanmalı;
    /// aksi halde sunucu UTC ise gün sınırı Türkiye saatiyle 03:00'e kayar.
    /// </summary>
    public static DateTime StartOfTodayUtc(DateTime utcNow)
    {
        var localStart = ToLocal(utcNow).Date;

        return TimeZoneInfo.ConvertTimeToUtc(
            DateTime.SpecifyKind(localStart, DateTimeKind.Unspecified),
            Zone);
    }

    public static (TimeOnly Open, TimeOnly Close) GetHours(DayOfWeek day) => Schedule[day];

    public static bool IsOpenAt(DateTime utc)
    {
        var local = ToLocal(utc);
        var (open, close) = GetHours(local.DayOfWeek);
        return IsOpenNow(local, open, close);
    }

    public static bool IsReservationAllowedAt(DateTime utc)
    {
        var local = ToLocal(utc);
        var (open, close) = GetHours(local.DayOfWeek);
        return local.TimeOfDay >= open.ToTimeSpan() &&
               local.TimeOfDay <= (close.ToTimeSpan() - LastReservationBeforeClose);
    }

    public static string TodayHoursText(DateTime utc)
    {
        var local = ToLocal(utc);
        var (open, close) = GetHours(local.DayOfWeek);
        return $"{open:HH\\:mm}–{close:HH\\:mm}";
    }

    public static IReadOnlyList<(string Day, string Hours)> WeeklyHours() =>
    [
        ("Pazartesi", Format(DayOfWeek.Monday)),
        ("Salı", Format(DayOfWeek.Tuesday)),
        ("Çarşamba", Format(DayOfWeek.Wednesday)),
        ("Perşembe", Format(DayOfWeek.Thursday)),
        ("Cuma", Format(DayOfWeek.Friday)),
        ("Cumartesi", Format(DayOfWeek.Saturday)),
        ("Pazar", Format(DayOfWeek.Sunday))
    ];

    private static string Format(DayOfWeek day)
    {
        var (open, close) = GetHours(day);
        return $"{open:HH\\:mm}–{close:HH\\:mm}";
    }

    private static bool IsOpenNow(DateTime local, TimeOnly open, TimeOnly close)
    {
        var t = TimeOnly.FromDateTime(local);
        return t >= open && t < close;
    }

    public static bool UsedFallbackZone { get; private set; }

    public static TimeZoneInfo ResolveZone()
    {
        foreach (var id in new[] { TimeZoneId, "Turkey Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        // Sunucuda tzdata yoksa Europe/Istanbul bulunamaz. Türkiye 2016'dan beri sabit UTC+3
        // (yaz saati uygulaması yok) olduğundan sabit kaydırmalı bölge birebir doğrudur.
        UsedFallbackZone = true;

        return TimeZoneInfo.CreateCustomTimeZone(
            "TRT",
            TimeSpan.FromHours(3),
            "Türkiye Saati (UTC+3)",
            "TRT");
    }
}
