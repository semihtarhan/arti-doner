namespace ArtiDoner.Services;

/// <summary>
/// Geliştirme ortamında gönderilen doğrulama kodlarını ekranda göstermek için
/// bellek içi, kısa ömürlü bir kutu. Canlıda kullanılmaz.
/// </summary>
public sealed class DevCodeSink
{
    private readonly Dictionary<string, (string Code, DateTime SavedAt)> _codes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock _gate = new();

    public void Set(string orderCode, string code)
    {
        lock (_gate)
        {
            _codes[orderCode] = (code, DateTime.UtcNow);
            PurgeOldEntries();
        }
    }

    public string? TryGet(string orderCode)
    {
        lock (_gate)
        {
            PurgeOldEntries();
            return _codes.TryGetValue(orderCode, out var entry) ? entry.Code : null;
        }
    }

    private void PurgeOldEntries()
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-30);
        foreach (var key in _codes.Where(x => x.Value.SavedAt < cutoff).Select(x => x.Key).ToList())
        {
            _codes.Remove(key);
        }
    }
}
