using Microsoft.EntityFrameworkCore;
using Modular.Web.Application.Abstractions;
using Modular.Web.Application.Licensing.Contracts;
using Modular.Web.Application.Quota.Contracts;
using Modular.Web.Infrastructure.Licensing;
using Modular.Web.Infrastructure.Payments;
using Modular.Web.Infrastructure.Persistence;
using Modular.Web.Infrastructure.Persistence.Repositories;
using Modular.Web.Infrastructure.Quotas;
using Modular.Web.Infrastructure.Runtime.Identity;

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

// ثبت Identity و نقش‌ها
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
})
.AddRoles<ApplicationRole>()
.AddEntityFrameworkStores<LicenseGeneratorDbContext>();

// مپ اینترفیس DbContext
builder.Services.AddScoped<ILicenseGeneratorDbContext>(provider =>
    provider.GetRequiredService<LicenseGeneratorDbContext>());

builder.Services.AddScoped<ILicenseIssuerService, LicenseIssuerService>();

// ۳. درگاه پرداخت
builder.Services.AddHttpClient<IPaymentGatewayService, ZarinPalPaymentGateway>();

// ۴. سرویس سهمیه
builder.Services.AddScoped<IQuotaValidatorService, QuotaValidatorService>();

// ثبت ILicenseRepository در DI Container
builder.Services.AddScoped<ILicenseRepository, LicenseRepository>();

// ۵. تنظیم صحیح کوکی Identity
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "Modular.LicenseGenerator.Auth";
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Administrator"));
});

// ۵.۱. ثبت کش و سرویس نشست (Session) جهت ذخیره‌سازی داده‌های فرآیند خرید و پرداخت
builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.Name = ".Modular.LicenseGenerator.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// ۶. فعال‌سازی هم‌زمان MVC و Razor Pages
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

// فعال‌سازی میان‌افزار Session (حتماً قبل از احراز هویت و روت‌های اجرایی)
app.UseSession();

// میان‌افزارهای احراز هویت و دسترسی
app.UseAuthentication();
app.UseAuthorization();

// ریدایرکت ریشه به پنل ادمین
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

app.MapRazorPages();
app.MapControllers();

// اجرای Seeder برای ساخت نقش‌ها و کاربران سطوح مختلف
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await IdentityDataSeeder.SeedRolesAndUsersAsync(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "خطایی در ثبت اولیه نقش‌ها و کاربران رخ داد.");
    }
}

app.Run();
