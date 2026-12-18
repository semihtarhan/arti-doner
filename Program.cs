using System.Text.Encodings.Web;
using System.Threading.RateLimiting;
using ArtiDoner.Data;
using ArtiDoner.Options;
using ArtiDoner.Security;
using ArtiDoner.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection tanımlı değil. " +
        "dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"...\" komutunu çalıştırın.");

// Render gibi platformlar postgres:// URI biçiminde bağlantı dizesi verir; Npgsql biçimine çevir.
connectionString = ConnectionStringNormalizer.Normalize(connectionString);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<DonerDbContext>(options => options.UseNpgsql(connectionString));

// ---- Yapılandırma doğrulaması (canlıda eksik ayarla açılmayı engelle) ----

var verificationEnabled = builder.Configuration.GetValue<bool?>("Verification:Enabled") ?? true;

if (verificationEnabled)
{
    var pepper = builder.Configuration["Verification:Pepper"];

    if (string.IsNullOrWhiteSpace(pepper))
    {
        if (!builder.Environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Verification:Pepper tanımlı değil. Canlıda Verification__Pepper ortam değişkeniyle en az 32 karakterlik gizli bir değer verin.");
        }

        // Geliştirmede kolaylık: geçici anahtar üret (uygulama yeniden başlayınca kodlar geçersiz olur).
        builder.Configuration["Verification:Pepper"] = Convert.ToHexString(
            System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
    }
}
else
{
    // E-posta doğrulama geçici olarak kapalı: pepper ve SMTP zorunlu değil.
    // Tekrar açmak için Verification__Enabled=true yapın (pepper + SMTP gerekir).
}

if (!builder.Environment.IsDevelopment())
{
    // Esnaf girişi yapılandırılmadıysa panel kilitli kalır; sessizce açmak yerine başlatmayı durdur.
    // Öncelik kullanıcı adıdır; eski kurulumlar için Admin:Email geriye dönük uyumlu yedektir.
    var adminUsername = builder.Configuration["Admin:Username"];

    if (string.IsNullOrWhiteSpace(adminUsername))
    {
        adminUsername = builder.Configuration["Admin:Email"];
    }

    // Boş JSON değeri ("") null değildir; önce hash, boşsa düz şifre kontrol edilir.
    var adminSecret = builder.Configuration["Admin:PasswordHash"];

    if (string.IsNullOrWhiteSpace(adminSecret))
    {
        adminSecret = builder.Configuration["Admin:Password"];
    }

    if (string.IsNullOrWhiteSpace(adminUsername) || string.IsNullOrWhiteSpace(adminSecret))
    {
        throw new InvalidOperationException(
            "Esnaf girişi yapılandırılmadı. Admin__Username ve Admin__Password (veya Admin__PasswordHash) ortam değişkenlerini tanımlayın. " +
            "(Eski kurulumlar için Admin__Email geriye dönük uyumlu yedek olarak kabul edilir.)");
    }
}

builder.Services.Configure<VerificationOptions>(builder.Configuration.GetSection(VerificationOptions.SectionName));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.SectionName));
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection(AdminOptions.SectionName));
builder.Services.Configure<ShopOptions>(builder.Configuration.GetSection(ShopOptions.SectionName));
builder.Services.Configure<RetentionOptions>(builder.Configuration.GetSection(RetentionOptions.SectionName));

builder.Services.AddSingleton<AdminAuthService>();

builder.Services
    .AddAuthentication(AdminAuth.Scheme)
    .AddCookie(AdminAuth.Scheme, options =>
    {
        options.Cookie.Name = "ArtiDoner.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.LoginPath = "/Admin/Login";
        options.LogoutPath = "/Admin/Logout";
        options.AccessDeniedPath = "/Admin/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AdminAuth.Policy, policy =>
        policy.AddAuthenticationSchemes(AdminAuth.Scheme).RequireAuthenticatedUser());
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<CheckoutDraftStore>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<ShopStateService>();
builder.Services.AddScoped<VerificationCodeService>();
builder.Services.AddSingleton<DevCodeSink>();
builder.Services.AddHostedService<PendingOrderCleanupService>();
builder.Services.AddHostedService<PersonalDataRetentionService>();

builder.Services.AddSingleton<IEmailSender>(sp =>
{
    var verification = sp.GetRequiredService<IOptions<VerificationOptions>>().Value;

    // E-posta doğrulama kapalıyken SMTP'ye hiç bağlanılmaz, yapılandırma da gerekmez.
    if (!verification.Enabled)
    {
        return ActivatorUtilities.CreateInstance<NoOpEmailSender>(sp);
    }

    var smtp = sp.GetRequiredService<IOptions<SmtpOptions>>().Value;

    if (string.IsNullOrWhiteSpace(smtp.Host))
    {
        var environment = sp.GetRequiredService<IWebHostEnvironment>();

        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Smtp:Host tanımlı değil. Canlıda e-posta gönderimi için Smtp__Host, Smtp__User, Smtp__Password ve Smtp__FromAddress ayarlayın. " +
                "E-posta doğrulamayı geçici olarak kapatmak için Verification__Enabled=false yapın.");
        }

        return ActivatorUtilities.CreateInstance<ConsoleEmailSender>(sp);
    }

    return ActivatorUtilities.CreateInstance<SmtpEmailSender>(sp);
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("order-write", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy("verify-code", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 12,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy("admin-login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 8,
                Window = TimeSpan.FromMinutes(5),
                QueueLimit = 0
            }));
});

var app = builder.Build();

// Render gibi ters vekillerin arkasında gerçek IP ve şemayı al.
// Ters vekil olmadan çalıştırılırsa zararsızdır (başlık yoksa etkisizdir).
var forwardedHeaders = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost,
    ForwardLimit = 2
};

// Render'in vekil IP'leri sabit değil; gelen başlıklara güvenmek için bilinen ağ listesini temizle.
forwardedHeaders.KnownIPNetworks.Clear();
forwardedHeaders.KnownProxies.Clear();

app.UseForwardedHeaders(forwardedHeaders);

app.Logger.LogInformation(
    "Dükkan saat dilimi: {ZoneId} (sunucunun yerel saat diliminden bağımsız).",
    ArtiDoner.Models.ShopHours.TimeZone.Id);

if (ArtiDoner.Models.ShopHours.UsedFallbackZone)
{
    app.Logger.LogWarning(
        "Europe/Istanbul saat dilimi sunucuda bulunamadı (tzdata yok); sabit UTC+3 kullanılıyor.");
}

if (app.Environment.IsDevelopment() &&
    DateTime.TryParse(
        app.Configuration["Shop:NowOverrideUtc"],
        System.Globalization.CultureInfo.InvariantCulture,
        System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal,
        out var nowOverride))
{
    ArtiDoner.Models.ShopHours.UtcOverride = nowOverride;
    app.Logger.LogWarning("Geliştirme modu: dükkan saati {Now} olarak sabitlendi (Shop:NowOverrideUtc).", nowOverride);
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DonerDbContext>();
    await SeedData.InitializeAsync(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Error", "?statusCode={0}");

// Basit güvenlik başlıkları
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;

    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

    if (!app.Environment.IsDevelopment() &&
        !string.Equals(app.Configuration["Security:DisableCsp"], "true", StringComparison.OrdinalIgnoreCase))
    {
        headers["Content-Security-Policy"] =
            "default-src 'self'; " +
            "img-src 'self' data:; " +
            "style-src 'self' 'unsafe-inline'; " +
            "script-src 'self'; " +
            "font-src 'self'; " +
            "connect-src 'self'; " +
            "frame-ancestors 'none'; " +
            "base-uri 'self'; " +
            "form-action 'self'";
    }

    await next();
});

app.UseHttpsRedirection();
app.UseRouting();
app.UseSession();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/healthz", async (DonerDbContext db, CancellationToken cancellationToken) =>
{
    try
    {
        return await db.Database.CanConnectAsync(cancellationToken)
            ? Results.Ok(new { status = "ok" })
            : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
    catch
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
});

// MapStaticAssets, yayınlanmış (publish) çıktıdaki önceden sıkıştırılmış (.br/.gz)
// dosyaları kullanır. Publish edilmemiş bir derleme Production modunda çalıştırılırsa
// bu dosyalar bulunamaz ve tarayıcı boş yanıt alır. Böyle bir durumda klasik
// statik dosya sunumuna düş.
var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
var precompressedAssetsPresent = File.Exists(Path.Combine(webRoot, "js", "site.js.br"));
var useFingerprintedAssets = app.Environment.IsDevelopment() || precompressedAssetsPresent;

if (!useFingerprintedAssets)
{
    app.Logger.LogWarning(
        "Önceden sıkıştırılmış statik dosyalar bulunamadı (publish edilmemiş derleme). " +
        "Klasik statik dosya sunumu kullanılıyor. Canlıda 'dotnet publish' çıktısını kullanın.");
}

if (useFingerprintedAssets)
{
    app.MapStaticAssets();

    app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}")
        .WithStaticAssets();
}
else
{
    app.UseStaticFiles();

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}");
}

app.Run();
