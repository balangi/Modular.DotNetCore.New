using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Modular.Infrastructure.Runtime.Modules;
using Modular.Web.Authorization;
using Modular.Web.Navigation;
using Modular.Web.Support;
using System.Reflection;
using System.Runtime.Loader;

// اضافه کردن فضای نام‌های مربوط به لایسنس زیرساختی در صورت نیاز
// using Modular.Infrastructure.Runtime.Licensing;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IAuthorizationPolicyProvider, ModuleAuthorizationPolicyProvider>();
builder.Services.AddSingleton<IAuthorizationHandler, ModuleAuthorizationHandler>();
builder.Services.AddSingleton<IModuleService, InMemoryModuleService>();

// جایگزینی سرویس لایسنس تستی (InMemory) با سرویس لایسنس مبتنی بر فایل/کلید عمومی
// در اینجا می‌توانید پیکربندی ECDSA و خواندن فایل .lic را تزریق کنید:
builder.Services.AddSingleton<Modular.Web.Support.ILicenseService, RealLicenseService>();

builder.Services.AddSingleton<IAuthenticationService, MockAuthenticationService>();
builder.Services.AddSingleton<IMenuService, MenuService>();
builder.Services.AddSingleton<IPanelLayoutService, PanelLayoutService>();

// ۱. بارگذاری پویا و کشف ماژول‌ها از پوشه Modules (پیش از ساخت کانتینر DI)
var modulesDirectory = Path.Combine(builder.Environment.ContentRootPath, "Modules");
if (!Directory.Exists(modulesDirectory))
{
    Directory.CreateDirectory(modulesDirectory);
}

var discovery = new ModuleDiscovery();
var discoveredModules = discovery.Discover(new[] { modulesDirectory });

var mvcBuilder = builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// ثبت سرویس‌های ماژول‌های فعال و افزودن ApplicationPart به MVC
foreach (var descriptor in discoveredModules.Where(m => m.IsActive))
{
    try
    {
        var assembly = AssemblyLoadContext.Default
            .LoadFromAssemblyPath(descriptor.AssemblyPath);

        var moduleType = assembly.GetTypes()
            .FirstOrDefault(type =>
                typeof(IRuntimeModule).IsAssignableFrom(type) &&
                type.IsClass &&
                !type.IsAbstract);

        if (moduleType is null)
        {
            Console.WriteLine(
                $"No IRuntimeModule implementation found in: {assembly.FullName}");

            continue;
        }

        if (Activator.CreateInstance(moduleType) is not IRuntimeModule moduleInstance)
        {
            Console.WriteLine(
                $"Could not create module instance: {moduleType.FullName}");

            continue;
        }

        moduleInstance.ConfigureServices(builder.Services);
        mvcBuilder.AddApplicationPart(assembly);

        Console.WriteLine(
            $"Loaded module: {moduleInstance.Id} - {moduleInstance.Version}");
    }
    catch (ReflectionTypeLoadException ex)
    {
        var loaderErrors = string.Join(
            Environment.NewLine,
            ex.LoaderExceptions
                .Where(error => error is not null)
                .Select(error => error!.Message));

        Console.WriteLine(
            $"Failed to inspect module assembly '{descriptor.AssemblyPath}':{Environment.NewLine}{loaderErrors}");
    }
    catch (Exception ex)
    {
        Console.WriteLine(
            $"Failed to load module '{descriptor.Id}': {ex}");
    }
}

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = MockIdentityDefaults.Scheme;
    options.DefaultChallengeScheme = MockIdentityDefaults.Scheme;
    options.DefaultSignInScheme = MockIdentityDefaults.Scheme;
})
.AddCookie(MockIdentityDefaults.Scheme, options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Public/Home/AccessDenied";
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Administrator"));
    options.AddPolicy("AccountingAccess", policy => policy.AddRequirements(new ModuleRequirement("Accounting", "Accounting")));
    options.AddPolicy("FederationAccess", policy => policy.AddRequirements(new ModuleRequirement("Federation", "SportsFederation")));
});

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Public/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// بارگذاری پویای فایل‌های استاتیکِ Embedded از اسمبلی ماژول‌ها
var modulesPath = Path.Combine(builder.Environment.ContentRootPath, "Modules");
if (Directory.Exists(modulesPath))
{
    foreach (var moduleDir in Directory.GetDirectories(modulesPath))
    {
        var moduleName = Path.GetFileName(moduleDir);
        var assemblyName = $"Modular.Modules.{moduleName}";
        var assembly = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(a => a.GetName().Name == assemblyName);

        if (assembly != null)
        {
            try
            {
                var fileProvider = new Microsoft.Extensions.FileProviders.ManifestEmbeddedFileProvider(assembly, "wwwroot");

                app.UseStaticFiles(new StaticFileOptions
                {
                    FileProvider = fileProvider,
                    RequestPath = $"/modules/{moduleName.ToLower()}"
                });
            }
            catch
            {
                // نادیده گرفتن در صورت عدم وجود پوشه استاتیک داخلی
            }
        }
    }
}

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute("areas", "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute("default", "{controller=Account}/{action=Login}/{id?}");

// دیباگ و لاگ نگاری اکشن‌ها
var actionProvider = app.Services.GetRequiredService<IActionDescriptorCollectionProvider>();
var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("RuntimeInspection");
var actionDescriptors = actionProvider.ActionDescriptors.Items;

logger.LogWarning("Total MVC action descriptors: {Count}", actionDescriptors.Count);
Console.Error.WriteLine($"Total MVC action descriptors: {actionDescriptors.Count}");

foreach (var actionDescriptor in actionDescriptors)
{
    if (actionDescriptor is not ControllerActionDescriptor controllerAction) continue;

    var controllerType = controllerAction.ControllerTypeInfo;
    var controllerAssembly = controllerType.Assembly;
    var routeText = string.IsNullOrWhiteSpace(controllerAction.RouteValues["area"])
        ? $"/{controllerAction.ControllerName}/{controllerAction.ActionName}"
        : $"/{controllerAction.RouteValues["area"]}/{controllerAction.ControllerName}/{controllerAction.ActionName}";

    logger.LogWarning("MVC ACTION | Route: {Route} | Controller: {Type}", routeText, controllerType.FullName);
}

app.Run();


