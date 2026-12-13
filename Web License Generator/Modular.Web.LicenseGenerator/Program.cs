using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Modular.Web.Application.Licensing.Contracts;
using Modular.Web.Application.Quota.Contracts;
using Modular.Web.Infrastructure.Licensing;
using Modular.Web.Infrastructure.Payments;
using Modular.Web.Infrastructure.Persistence;
using Modular.Web.Infrastructure.Quotas;

var builder = WebApplication.CreateBuilder(args);

// ۱. ثبت دیتابیس
builder.Services.AddDbContext<LicenseGeneratorDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ۲. ثبت سرویس‌های لایسنس و کلیدهای رمزنگاری
builder.Services.AddSingleton<ILicenseTokenSigner>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var privateKey = config["Licensing:PrivateKeyPem"] ?? throw new InvalidOperationException("Licensing:PrivateKeyPem is missing.");
    var publicKey = config["Licensing:PublicKeyPem"];
    return new EcdsaLicenseTokenSigner(privateKey, publicKey);
});

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<LicenseGeneratorDbContext>(); // یا DbContext مربوط به Identity

// اگر کنترلر شما به صورت اینترفیس وابستگی دارد، آن را هم مپ کنید:
builder.Services.AddScoped<ILicenseGeneratorDbContext>(provider =>
    provider.GetRequiredService<LicenseGeneratorDbContext>());

builder.Services.AddScoped<ILicenseIssuerService, LicenseIssuerService>();

// ۳. درگاه پرداخت
builder.Services.AddHttpClient<IPaymentGatewayService, ZarinPalPaymentGateway>();

// ۴. سرویس سهمیه
builder.Services.AddScoped<IQuotaValidatorService, QuotaValidatorService>();

// ۵. تنظیم احراز هویت متناسب با ساختار Identity/Pages در تصویر ۲
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.Cookie.Name = "Modular.LicenseGenerator.Auth";
        options.LoginPath = "/Identity/Account/Login"; // هدایت به صفحه لاگین درون Areas/Identity
        options.LogoutPath = "/Identity/Account/Logout";
        options.AccessDeniedPath = "/Identity/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

// ۶. فعال‌سازی هم‌زمان MVC و Razor Pages (برای صفحات Identity)
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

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

// ریدارکت ریشه به پنل ادمین
app.MapGet("/", context =>
{
    context.Response.Redirect("/Admin");
    return Task.CompletedTask;
});

// ۷. ثبت روت‌ها
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages(); // مپ کردن صفحات Areas/Identity/Pages
app.MapControllers();

app.Run();
