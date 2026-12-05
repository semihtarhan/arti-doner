namespace ArtiDoner.Security;

public static class AdminAuth
{
    public const string Scheme = "AdminCookie";

    public const string Policy = "AdminOnly";

    public const string EmailClaim = "admin:email";
}
