using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Modular.Web.Application.Licensing.Contracts;
using Modular.Web.Application.Quota.Contracts;
using Modular.Web.Infrastructure.Licensing;
using Modular.Web.Infrastructure.Payments;
using Modular.Web.Infrastructure.Persistence;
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

// ۳. ثبت احراز هویت و Identity (فقط یک‌بار به همراه ApplicationRole)
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
})
.AddEntityFrameworkStores<LicenseGeneratorDbContext>()
.AddDefaultTokenProviders();

// تنظیم کوکی پیش‌فرض Identity بدون تداخل با AuthenticationOptions
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "Modular.LicenseGenerator.Auth";
    options.LoginPath = "/Identity/Account/Login"; // هدایت به صفحه لاگین درون Areas/Identity
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

// ۴. سرویس‌ها و اینترفیس‌های لایه Application و Infrastructure
builder.Services.AddScoped<ILicenseGeneratorDbContext>(provider =>
    provider.GetRequiredService<LicenseGeneratorDbContext>());

builder.Services.AddScoped<ILicenseIssuerService, LicenseIssuerService>();

// ۵. درگاه پرداخت
builder.Services.AddHttpClient<IPaymentGatewayService, ZarinPalPaymentGateway>();

// ۶. سرویس سهمیه
builder.Services.AddScoped<IQuotaValidatorService, QuotaValidatorService>();

builder.Services.AddAuthorization();

// ۷. فعال‌سازی هم‌زمان MVC و Razor Pages (برای صفحات Identity)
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

// ۸. ثبت روت‌ها
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages(); // مپ کردن صفحات Areas/Identity/Pages
app.MapControllers();

// ۹. اجرای Seeder برای ساخت نقش‌ها و کاربران سطوح مختلف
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
