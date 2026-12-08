using System.Text.Json;
using ArtiDoner.Models;

namespace ArtiDoner.Services;

/// <summary>Checkout ile KVKK onay adımı arasındaki sipariş taslağını oturumda tutar.</summary>
public sealed class CheckoutDraftStore(IHttpContextAccessor httpContextAccessor)
{
    private const string SessionKey = "artidoner.checkout.draft.v1";

    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Save(CheckoutDraft draft)
    {
        draft.CreatedAt = DateTime.UtcNow;

        httpContextAccessor.HttpContext?.Session
            .SetString(SessionKey, JsonSerializer.Serialize(draft, JsonOptions));
    }

    public CheckoutDraft? Get()
    {
        var session = httpContextAccessor.HttpContext?.Session;
        var json = session?.GetString(SessionKey);

        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            var draft = JsonSerializer.Deserialize<CheckoutDraft>(json, JsonOptions);

            if (draft is null)
            {
                return null;
            }

            if (draft.CreatedAt.Add(Lifetime) < DateTime.UtcNow)
            {
                Clear();
                return null;
            }

            return draft;
        }
        catch (JsonException)
        {
            Clear();
            return null;
        }
    }

    public void Clear()
    {
        httpContextAccessor.HttpContext?.Session.Remove(SessionKey);
    }
}
