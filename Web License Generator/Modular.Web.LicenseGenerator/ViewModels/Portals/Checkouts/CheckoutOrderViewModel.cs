using System.ComponentModel.DataAnnotations;

namespace Modular.Web.LicenseGenerator.ViewModels.Portals.Checkouts;

public sealed class CheckoutOrderViewModel
{
    [Required(ErrorMessage = "انتخاب نوع نرم‌افزار / ویرایش الزامی است.")]
    [Display(Name = "نوع نرم‌افزار")]
    public string EditionType { get; set; } = "Accounting";

    [Required(ErrorMessage = "مدت زمان اعتبار الزامی است.")]
    [Range(1, 60, ErrorMessage = "مدت اعتبار باید بین ۱ تا ۶۰ ماه باشد.")]
    [Display(Name = "مدت اعتبار (ماه)")]
    public int DurationMonths { get; set; } = 12;

    [Display(Name = "دامنه مجاز")]
    public string? TargetDomain { get; set; }

    [Display(Name = "شناسه سخت‌افزاری (اختیاری)")]
    public string? HardwareId { get; set; }

    [Required(ErrorMessage = "نام شخص یا سازمان الزامی است.")]
    [Display(Name = "نام خریدار / سازمان")]
    public string CustomerName { get; set; } = string.Empty;

    [Display(Name = "مبلغ قابل پرداخت (تومان)")]
    public decimal Amount { get; set; }
}

