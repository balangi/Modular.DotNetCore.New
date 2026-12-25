#nullable enable
using System.ComponentModel.DataAnnotations;

namespace Modular.Web.LicenseGenerator.ViewModels.Portals.Profiles;

public sealed class ProfileViewModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "نام و نام خانوادگی الزامی است.")]
    [StringLength(256, ErrorMessage = "نام نباید بیشتر از 256 کاراکتر باشد.")]
    [Display(Name = "نام کامل")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "کد ملی / شناسه ملی")]
    [StringLength(20, ErrorMessage = "شناسه ملی نامعتبر است.")]
    public string? NationalId { get; set; }

    [Required(ErrorMessage = "ایمیل الزامی است.")]
    [EmailAddress(ErrorMessage = "فرمت ایمیل نامعتبر است.")]
    [Display(Name = "پست الکترونیک")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "شماره تماس نامعتبر است.")]
    [Display(Name = "شماره تماس")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "نام سازمان / شرکت")]
    [StringLength(256)]
    public string? CompanyName { get; set; }

    [Display(Name = "شناسه سخت‌افزاری سیستم (Hardware ID)")]
    [StringLength(128, ErrorMessage = "شناسه سخت‌افزاری طول غیرمجاز دارد.")]
    public string? HardwareId { get; set; }

    [Display(Name = "دامنه مجاز لایسنس (Target Domain)")]
    [StringLength(256, ErrorMessage = "نام دامنه طول غیرمجاز دارد.")]
    public string? TargetDomain { get; set; }
}
