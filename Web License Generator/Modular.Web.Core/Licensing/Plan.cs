#nullable enable

namespace Modular.Web.Core.Licensing;

public sealed class Plan
{
    private Plan() { } // سازنده خصوصی برای EF Core

    public Plan(Guid id, string name, string code, decimal price, int durationDays, string? description = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("Plan id cannot be empty.", nameof(id));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Plan name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Plan code is required.", nameof(code));
        if (price < 0) throw new ArgumentOutOfRangeException(nameof(price), "Price cannot be negative.");

        Id = id;
        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        Price = price;
        DurationDays = durationDays;
        Description = description?.Trim();
        IsActive = true;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int DurationDays { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? UpdatedAtUtc { get; private set; }

    public void Update(string name, string code, decimal price, int durationDays, string? description, bool isActive)
    {
        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        Price = price;
        DurationDays = durationDays;
        Description = description?.Trim();
        IsActive = isActive;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
