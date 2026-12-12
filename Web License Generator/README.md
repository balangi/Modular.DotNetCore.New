# ساختار پروژه‌ها، پوشه‌ها و فایل‌های سامانه مولد لایسنس

این ساختار مستقیماً روی پروژه Modular.Web.LicenseGenerator اعمال می‌شود:

```text
Modular.Web.LicenseGenerator/
│
├── Areas/
│   ├── Admin/                         # پنل مدیریت مرکزی صادرکننده
│   │   ├── Controllers/
│   │   │   ├── DashboardController.cs     # آمار فروش، درآمدهای اخیر، لایسنس‌های رو به انقضا
│   │   │   ├── LicensesController.cs      # لیست، صدور دستی، ابطال (Revoke)، ویرایش سهمیه
│   │   │   ├── PlansController.cs         # مدیریت پلن‌ها، قیمت‌گذاری و بسته‌ها
│   │   │   ├── CustomersController.cs     # مشاهده لیست مشتریان و کنترل دسترسی
│   │   │   └── AuditController.cs         # بررسی لاگ‌های اعتبارسنجی و تخلفات
│   │   └── Views/
│   │
│   └── Portal/                        # پنل مشتری و خریدار لایسنس
│       ├── Controllers/
│       │   ├── MyLicensesController.cs    # مشاهده لایسنس‌های فعال، تمدید، دانلود فایل .lic
│       │   ├── CheckoutController.cs      # ایجاد فاکتور، پرداخت آنلاین، دریافت توکن پس از خرید
│       │   └── ProfileController.cs       # تکمیل مشخصات سخت‌افزاری و دامنه مجاز
│       └── Views/
│
├── Core/
│   ├── Enums/
│   │   ├── LicenseStatus.cs           # Active, Expired, Revoked, Suspended
│   │   ├── OrderStatus.cs             # Pending, Paid, Failed
│   │   └── EditionType.cs             # Accounting, FederationTT, General
│   └── Models/
│       ├── LicensePayload.cs          # مدل استاندارد امضای دوتایی
│       └── LicenseQuotaLimits.cs
│
├── Data/
│   ├── LicenseGeneratorDbContext.cs   # DBContext تفکیک‌شده سامانه مرکزی
│   ├── Configurations/                # پیکربندی جدول‌های EF Core با Fluent API
│   └── Migrations/
│
├── Services/
│   ├── Crypto/
│   │   ├── ILicenseTokenSigner.cs     # اینترفیس تولید امضای دیجیتال
│   │   └── EcdsaLicenseTokenSigner.cs # اجرای عملیات امضا با ECDsa-SHA256 و کلید خصوصی
│   ├── Licensing/
│   │   ├── ILicenseIssuerService.cs   # کنترل سهمیه، ذخیره در دیتابیس و صدور توکن
│   │   └── LicenseIssuerService.cs
│   ├── Payments/
│   │   ├── IPaymentGatewayService.cs  # درگاه پرداخت
│   │   └── ZarinPalPaymentGateway.cs
│   └── Quota/
│       ├── IQuotaValidatorService.cs  # اعتبارسنجی تطابق درخواست با محدودیت‌ها
│       └── QuotaValidatorService.cs
│
├── Controllers/
│   └── Api/
│       └── LicenseSyncController.cs   # اندپوینت اختیاری استعلام آنلاین وضعیت (ابطال/استعلام ابری)
│
├── appsettings.json                   # مسیر نگهداری PrivateKeyBase64 (یا اتصال به KeyVault)
└── Program.cs                         # رجیستر سرویس‌های صدور، Identity و پایگاه داده