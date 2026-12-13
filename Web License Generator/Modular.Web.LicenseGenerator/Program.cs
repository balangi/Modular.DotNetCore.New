using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Modular.Web.Application.Licensing.Contracts;
using Modular.Web.Application.Quota.Contracts;
using Modular.Web.Infrastructure.Licensing;
using Modular.Web.Infrastructure.Payments;
using Modular.Web.Infrastructure.Persistence;
using Modular.Web.Infrastructure.Quotas;

var builder = WebApplication.CreateBuilder(args);

// ۱. ثبت پایگاه داده سامانه مرکزی لایسنس
builder.Services.AddDbContext<LicenseGeneratorDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ۲. ثبت سرویس‌های رمزنگاری و صدور لایسنس ECDSA
builder.Services.AddSingleton<ILicenseTokenSigner>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var privateKey = config["Licensing:PrivateKeyPem"] ?? throw new InvalidOperationException("Licensing:PrivateKeyPem is missing.");
    var publicKey = config["Licensing:PublicKeyPem"];
    return new EcdsaLicenseTokenSigner(privateKey, publicKey);
});

builder.Services.AddScoped<ILicenseIssuerService, LicenseIssuerService>();

// ۳. ثبت سرویس درگاه پرداخت زرین‌پال و HttpClient اختصاصی
builder.Services.AddHttpClient<IPaymentGatewayService, ZarinPalPaymentGateway>();

// ۴. ثبت سرویس اعتبارسنجی و ردیابی سهمیه‌ها (Quota)
builder.Services.AddScoped<IQuotaValidatorService, QuotaValidatorService>();

// ۵. ثبت سرویس احراز هویت با کوکی (حل مشکل DefaultChallengeScheme و خطای ۴۰۴/Authorize)
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    options.Cookie.Name = "Modular.LicenseGenerator.Auth";
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

builder.Services.AddAuthorization();

// ۶. افزودن کنترلرها و ویوها (MVC & API)
builder.Services.AddControllersWithViews();

var app = builder.Build();

// ۷. تنظیم پایپ‌لاین درخواست‌های HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// هدایت خودکار ریشه به ناحیه ادمین
app.MapGet("/", context =>
{
    context.Response.Redirect("/Admin");
    return Task.CompletedTask;
});

// ۸. ثبت روتینگ مپینگ کنترلرها و APIها
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.MapControllers(); // برای پشتیبانی از APIهای [ApiController] مثل LicenseSyncController

app.Run();
