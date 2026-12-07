using System.Threading.RateLimiting;
using ArtiDoner.Data;
using ArtiDoner.Options;
using ArtiDoner.Security;
using ArtiDoner.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection tanımlı değil. " +
        "dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"...\" komutunu çalıştırın.");

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<DonerDbContext>(options => options.UseNpgsql(connectionString));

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

builder.Services.Configure<VerificationOptions>(builder.Configuration.GetSection(VerificationOptions.SectionName));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.SectionName));
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection(AdminOptions.SectionName));
builder.Services.Configure<ShopOptions>(builder.Configuration.GetSection(ShopOptions.SectionName));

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
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<ShopStateService>();
builder.Services.AddScoped<VerificationCodeService>();
builder.Services.AddSingleton<DevCodeSink>();
builder.Services.AddHostedService<PendingOrderCleanupService>();

builder.Services.AddSingleton<IEmailSender>(sp =>
{
    var smtp = sp.GetRequiredService<IOptions<SmtpOptions>>().Value;

    if (string.IsNullOrWhiteSpace(smtp.Host))
    {
        var environment = sp.GetRequiredService<IWebHostEnvironment>();

        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Smtp:Host tanımlı değil. Canlıda e-posta gönderimi için Smtp__Host, Smtp__User, Smtp__Password ve Smtp__FromAddress ayarlayın.");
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
});

var app = builder.Build();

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

app.UseHttpsRedirection();
app.UseRouting();
app.UseSession();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
