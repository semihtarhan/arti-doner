using ArtiDoner.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ArtiDoner.Security;

/// <summary>
/// Esnaf kimlik bilgilerini doğrular. Şifre düz metin olarak saklanmaz:
/// yapılandırmadaki düz şifre açılışta PasswordHasher ile hash'lenir,
/// ya da doğrudan hazır hash (Admin:PasswordHash) kullanılır.
/// Giriş kimliği kullanıcı adıdır (Admin:Username). Eski kurulumlar için
/// Admin:Email değeri geriye dönük uyumlu yedek olarak kabul edilir.
/// </summary>
public sealed class AdminAuthService
{
    private readonly AdminOptions _options;
    private readonly PasswordHasher<AdminOptions> _hasher = new();
    private readonly string _effectiveHash;
    private readonly string _effectiveUsername;

    public AdminAuthService(IOptions<AdminOptions> options, ILogger<AdminAuthService> logger)
    {
        _options = options.Value;

        // Öncelik Username; boşsa eski Admin:Email değeri kullanıcı adı olarak kabul edilir.
        _effectiveUsername = !string.IsNullOrWhiteSpace(_options.Username)
            ? _options.Username.Trim()
            : _options.Email.Trim();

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
                "Esnaf girişi yapılandırılmadı. Admin:Username ve Admin:Password (veya Admin:PasswordHash) tanımlayın. " +
                "Örnek: dotnet user-secrets set \"Admin:Username\" \"esnaf\" " +
                "ve dotnet user-secrets set \"Admin:Password\" \"guclu-bir-sifre\"");
        }
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_effectiveUsername) && !string.IsNullOrWhiteSpace(_effectiveHash);

    public string DisplayName =>
        string.IsNullOrWhiteSpace(_options.DisplayName) ? "Esnaf" : _options.DisplayName;

    public bool Validate(string username, string password)
    {
        if (!IsConfigured || string.IsNullOrEmpty(password))
        {
            return false;
        }

        if (!string.Equals(username.Trim(), _effectiveUsername, StringComparison.OrdinalIgnoreCase))
        {
            // Zamanlama farkını azaltmak için yine de bir hash doğrulaması yap.
            _hasher.VerifyHashedPassword(_options, _effectiveHash, password);
            return false;
        }

        var result = _hasher.VerifyHashedPassword(_options, _effectiveHash, password);
        return result != PasswordVerificationResult.Failed;
    }
}
