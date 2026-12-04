using System.Security.Cryptography;
using System.Text;
using ArtiDoner.Data;
using ArtiDoner.Models.Entities;
using ArtiDoner.Models.Enums;
using ArtiDoner.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ArtiDoner.Services;

public enum VerifyOutcome
{
    Success,
    WrongCode,
    Expired,
    TooManyAttempts,
    NoActiveCode
}

public sealed record VerifyResult(VerifyOutcome Outcome, int RemainingAttempts, string Message);

public sealed record CodeSnapshot(
    int RemainingAttempts,
    int SecondsUntilResend,
    bool HasActiveCode,
    bool Expired);

public sealed class VerificationCodeService(
    DonerDbContext db,
    IOptions<VerificationOptions> options,
    ILogger<VerificationCodeService> logger)
{
    private readonly VerificationOptions _options = options.Value;

    public async Task<string> IssueAsync(PickupOrder order, CancellationToken cancellationToken = default)
    {
        if (_options.Pepper.Length < 16)
        {
            throw new InvalidOperationException(
                "Verification:Pepper en az 16 karakter olmalıdır. Ortam değişkeni veya user-secrets ile tanımlayın.");
        }

        var now = DateTime.UtcNow;

        // Önceki kullanılmamış kodları geçersiz kıl.
        var previous = await db.OrderVerificationCodes
            .Where(x => x.PickupOrderId == order.Id && !x.IsUsed)
            .ToListAsync(cancellationToken);

        foreach (var old in previous)
        {
            old.IsUsed = true;
        }

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        db.OrderVerificationCodes.Add(new OrderVerificationCode
        {
            PickupOrderId = order.Id,
            CodeHash = HashCode(order.Id, code),
            ExpiresAt = now.Add(_options.Expiry),
            AttemptCount = 0,
            IsUsed = false,
            CreatedAt = now
        });

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Doğrulama kodu üretildi. Sipariş: {OrderCode}, Kod: {Code}", order.OrderCode, code);

        return code;
    }

    public async Task<CodeSnapshot> GetSnapshotAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var latest = await db.OrderVerificationCodes
            .Where(x => x.PickupOrderId == orderId)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (latest is null)
        {
            return new CodeSnapshot(_options.MaxAttempts, 0, false, true);
        }

        var cooldownEnd = latest.CreatedAt.Add(_options.ResendCooldown);
        var secondsUntilResend = cooldownEnd > now ? (int)Math.Ceiling((cooldownEnd - now).TotalSeconds) : 0;
        var remainingAttempts = latest.IsUsed ? 0 : Math.Max(0, _options.MaxAttempts - latest.AttemptCount);
        var expired = latest.IsUsed || latest.ExpiresAt <= now || latest.AttemptCount >= _options.MaxAttempts;

        return new CodeSnapshot(remainingAttempts, secondsUntilResend, !latest.IsUsed, expired);
    }

    public async Task<bool> CanResendAsync(PickupOrder order, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var lastHourCount = await db.OrderVerificationCodes
            .CountAsync(x => x.PickupOrderId == order.Id && x.CreatedAt >= now.AddHours(-1), cancellationToken);

        if (lastHourCount > _options.MaxResendsPerHour)
        {
            return false;
        }

        var latestCreatedAt = await db.OrderVerificationCodes
            .Where(x => x.PickupOrderId == order.Id)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => (DateTime?)x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return latestCreatedAt is null || latestCreatedAt.Value.Add(_options.ResendCooldown) <= now;
    }

    public async Task<VerifyResult> VerifyAsync(PickupOrder order, string code, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var active = await db.OrderVerificationCodes
            .Where(x => x.PickupOrderId == order.Id && !x.IsUsed)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (active is null)
        {
            return new VerifyResult(VerifyOutcome.NoActiveCode, 0, "Aktif doğrulama kodu bulunamadı. Yeni kod isteyin.");
        }

        if (active.ExpiresAt <= now)
        {
            return new VerifyResult(VerifyOutcome.Expired, 0, "Doğrulama kodunun süresi doldu. Yeni kod isteyin.");
        }

        if (active.AttemptCount >= _options.MaxAttempts)
        {
            return new VerifyResult(VerifyOutcome.TooManyAttempts, 0, "Çok fazla yanlış deneme yapıldı. Yeni kod isteyin.");
        }

        if (!HashEquals(order.Id, code, active.CodeHash))
        {
            active.AttemptCount++;
            await db.SaveChangesAsync(cancellationToken);

            var remaining = Math.Max(0, _options.MaxAttempts - active.AttemptCount);
            var message = remaining == 0
                ? "Çok fazla yanlış deneme yapıldı. Yeni kod isteyin."
                : $"Kod hatalı. Kalan deneme hakkı: {remaining}.";

            return new VerifyResult(
                remaining == 0 ? VerifyOutcome.TooManyAttempts : VerifyOutcome.WrongCode,
                remaining,
                message);
        }

        active.IsUsed = true;
        order.IsEmailVerified = true;
        order.Status = OrderStatus.Received;

        await db.OrderVerificationCodes
            .Where(x => x.PickupOrderId == order.Id && !x.IsUsed)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsUsed, true), cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Sipariş doğrulandı: {OrderCode}", order.OrderCode);

        return new VerifyResult(VerifyOutcome.Success, 0, "Siparişiniz doğrulandı ve mutfağa iletildi.");
    }

    private string HashCode(int orderId, string code)
    {
        var key = Encoding.UTF8.GetBytes(_options.Pepper);
        var data = Encoding.UTF8.GetBytes($"{orderId}:{code}");
        return Convert.ToHexString(HMACSHA256.HashData(key, data)).ToLowerInvariant();
    }

    private bool HashEquals(int orderId, string code, string expectedHash)
    {
        var actual = HashCode(orderId, code);
        var actualBytes = Encoding.UTF8.GetBytes(actual);
        var expectedBytes = Encoding.UTF8.GetBytes(expectedHash);

        return actualBytes.Length == expectedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(actualBytes, expectedBytes);
    }
}
