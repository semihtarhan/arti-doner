using Npgsql;

namespace ArtiDoner.Data;

/// <summary>
/// Bağlantı dizesini Npgsql'in beklediği anahtar-değer biçimine çevirir.
/// Render (ve bazı platformlar) <c>postgres://kullanici:sifre@host:5432/veritabani</c>
/// URI biçiminde verir; Npgsql bu biçimi doğrudan anlamaz.
/// </summary>
public static class ConnectionStringNormalizer
{
    public static string Normalize(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return connectionString;
        }

        var trimmed = connectionString.Trim();

        var isUri = trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
                    || trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase);

        if (!isUri)
        {
            return trimmed;
        }

        var uri = new Uri(trimmed);

        var userInfo = uri.UserInfo.Split(':', 2);
        var username = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : "postgres";
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var database = uri.AbsolutePath.Trim('/');
        var isLocalHost = uri.Host is "localhost" or "127.0.0.1" or "::1";

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = string.IsNullOrWhiteSpace(database) ? "postgres" : database,
            Username = username,
            Password = password,
            // Bulut veritabanları TLS ister. Yerelde ise sertifika doğrulaması atlanır.
            // Npgsql 8+ içinde SslMode.Require şifreler ama sertifikayı doğrulamaz.
            SslMode = isLocalHost ? SslMode.Prefer : SslMode.Require
        };

        return builder.ConnectionString;
    }
}
