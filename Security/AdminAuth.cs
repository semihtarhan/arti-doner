namespace ArtiDoner.Security;

public static class AdminAuth
{
    public const string Scheme = "AdminCookie";

    public const string Policy = "AdminOnly";

    /// <summary>Oturumdaki esnaf kullanıcı adı claim'i (eski adı admin:email idi).</summary>
    public const string UsernameClaim = "admin:username";
}
