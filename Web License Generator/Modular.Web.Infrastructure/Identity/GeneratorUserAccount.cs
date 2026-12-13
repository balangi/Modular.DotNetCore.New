using Modular.Web.Infrastructure.Licensing;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modular.Web.Infrastructure.Identity;

public class GeneratorUserAccount
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public int PurchasedLicenseQuota { get; set; }
    public int ActivatedLicensesCount { get; set; }
    public List<LicensePurchaseOrder> LicensePurchases { get; set; } = new();
    public List<ActivatedMachine> ActivatedLicenses { get; set; } = new();
}
