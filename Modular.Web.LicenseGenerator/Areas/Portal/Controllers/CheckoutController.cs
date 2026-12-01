using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modular.Web.LicenseGenerator.Areas.Portal.ViewModels;

namespace Modular.Web.LicenseGenerator.Areas.Portal.Controllers;

[Area("Portal")]
[Authorize]
public sealed class CheckoutController : Controller
{
    [HttpGet]
    public IActionResult Index(string planCode)
    {
        if (string.IsNullOrEmpty(planCode))
            return RedirectToAction("Index", "Home");

        var viewModel = new CheckoutViewModel
        {
            PlanCode = planCode,
            PlanTitle = planCode == "MODULAR_FEDERATION_TT" ? "فدراسیون تنیس روی میز" : "حسابداری پیشرفته",
            PriceToman = planCode == "MODULAR_FEDERATION_TT" ? 5000000 : 3500000
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitOrder(CheckoutViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Index", model);

        // شبیه‌سازی اتصال به درگاه پرداخت و ثبت فاکتور
        // در صورت موفقیت، به درگاه هدایت می‌شود یا مستقیم لایسنس صادر می‌گردد
        await Task.CompletedTask;

        TempData["SuccessMessage"] = "سفارش با موفقیت ثبت شد و لایسنس شما صادر گردید.";
        return RedirectToAction("Index", "MyLicenses");
    }
}
