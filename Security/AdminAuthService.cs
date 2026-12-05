using ArtiDoner.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ArtiDoner.Security;

/// <summary>
/// Esnaf kimlik bilgilerini doğrular. Şifre düz metin olarak saklanmaz:
/// yapılandırmadaki düz şifre açılışta PasswordHasher ile hash'lenir,
/// ya da doğrudan hazır hash (Admin:PasswordHash) kullanılır.
/// </summary>
public sealed class AdminAuthService
{
    private readonly AdminOptions _options;
    private readonly PasswordHasher<AdminOptions> _hasher = new();
    private readonly string _effectiveHash;

    public AdminAuthService(IOptions<AdminOptions> options, ILogger<AdminAuthService> logger)
    {
        _options = options.Value;

        if (!string.IsNullOrWhiteSpace(_options.PasswordHash))
        {
            _effectiveHash = _options.PasswordHash.Trim();
        }
        else if (!string.IsNullOrWhiteSpace(_options.Password))
        {
            _effectiveHash = _hasher.HashPassword(_options, _options.Password);
        }
        else
        {
            _effectiveHash = string.Empty;
        }

        if (!IsConfigured)
        {
            logger.LogWarning(
                "Esnaf girişi yapılandırılmadı. Admin:Email ve Admin:Password (veya Admin:PasswordHash) tanımlayın. " +
                "Örnek: dotnet user-secrets set \"Admin:Email\" \"esnaf@artidoner.local\" " +
                "ve dotnet user-secrets set \"Admin:Password\" \"guclu-bir-sifre\"");
        }
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_options.Email) && !string.IsNullOrWhiteSpace(_effectiveHash);

    public string DisplayName =>
        string.IsNullOrWhiteSpace(_options.DisplayName) ? "Esnaf" : _options.DisplayName;

    public bool Validate(string email, string password)
    {
        if (!IsConfigured || string.IsNullOrEmpty(password))
        {
            return false;
        }

        if (!string.Equals(email.Trim(), _options.Email.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            // Zamanlama farkını azaltmak için yine de bir hash doğrulaması yap.
            _hasher.VerifyHashedPassword(_options, _effectiveHash, password);
            return false;
        }

        var result = _hasher.VerifyHashedPassword(_options, _effectiveHash, password);
        return result != PasswordVerificationResult.Failed;
    }
}
