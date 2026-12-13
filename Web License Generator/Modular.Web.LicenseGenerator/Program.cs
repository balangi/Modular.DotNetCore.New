using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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

// ۵. افزودن کنترلرها و ویوها (MVC & API) - رفع CS1061 با استانداردسازی تعریف کنترلرها
builder.Services.AddControllersWithViews();

var app = builder.Build();

// ۶. تنظیم پایپ‌لاین درخواست‌های HTTP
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

// ۷. ثبت روتینگ مپینگ کنترلرها و APIها
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.MapControllers(); // برای پشتیبانی از APIهای [ApiController] مثل LicenseSyncController

app.Run();
