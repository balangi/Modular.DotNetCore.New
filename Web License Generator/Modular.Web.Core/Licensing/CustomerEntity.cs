#nullable enable

namespace Modular.Web.Core.Licensing;

public sealed class CustomerEntity
{
    private CustomerEntity() { } // سازنده خصوصی برای EF Core

    public CustomerEntity(Guid id, string name, string? nationalId, string? email, string? phoneNumber, string? companyName)
    {
        if (id == Guid.Empty) throw new ArgumentException("Customer id cannot be empty.", nameof(id));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Customer name is required.", nameof(name));

        Id = id;
        FullName = name.Trim();
        NationalId = nationalId?.Trim();
        Email = email?.Trim();
        PhoneNumber = phoneNumber?.Trim();
        CompanyName = companyName?.Trim();
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string? NationalId { get; private set; }
    public string? Email { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? CompanyName { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? UpdatedAtUtc { get; private set; }

    public void Update(string name, string? nationalId, string? email, string? phoneNumber, string? companyName)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Customer name is required.", nameof(name));

        FullName = name.Trim();
        NationalId = nationalId?.Trim();
        Email = email?.Trim();
        PhoneNumber = phoneNumber?.Trim();
        CompanyName = companyName?.Trim();
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
