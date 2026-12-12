#nullable enable
using global::Modular.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Modular.Core.Licensing;

namespace Modular.Web.LicenseGenerator.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Administrator")]
public sealed class CustomersController(LicenseGeneratorDbContext dbContext) : Controller
{
    // GET: /Admin/Customers
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var customers = await dbContext.Customers
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return View(customers);
    }

    // GET: /Admin/Customers/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View(new CustomerEditModel());
    }

    // POST: /Admin/Customers/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerEditModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var customer = new Customer(
            id: Guid.NewGuid(),
            name: model.Name,
            nationalId: model.NationalId,
            email: model.Email,
            phoneNumber: model.PhoneNumber,
            companyName: model.CompanyName
        );

        dbContext.Customers.Add(customer);
        await dbContext.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Customers/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var customer = await dbContext.Customers.FindAsync(new object[] { id }, cancellationToken);
        if (customer == null)
        {
            return NotFound();
        }

        var model = new CustomerEditModel
        {
            Id = customer.Id,
            Name = customer.Name,
            NationalId = customer.NationalId,
            Email = customer.Email,
            PhoneNumber = customer.PhoneNumber,
            CompanyName = customer.CompanyName
        };

        return View(model);
    }

    // POST: /Admin/Customers/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, CustomerEditModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var customer = await dbContext.Customers.FindAsync(new object[] { id }, cancellationToken);
        if (customer == null)
        {
            return NotFound();
        }

        customer.Update(model.Name, model.NationalId, model.Email, model.PhoneNumber, model.CompanyName);
        await dbContext.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Customers/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var customer = await dbContext.Customers.FindAsync(new object[] { id }, cancellationToken);
        if (customer == null)
        {
            return NotFound();
        }

        // لایسنس‌های مرتبط با این مشتری
        var licenses = await dbContext.Licenses
            .Where(l => l.CustomerId == customer.Id.ToString())
            .ToListAsync(cancellationToken);

        var viewModel = new CustomerDetailsViewModel
        {
            Customer = customer,
            Licenses = licenses
        };

        return View(viewModel);
    }
}

public sealed class CustomerEditModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NationalId { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? CompanyName { get; set; }
}

public sealed class CustomerDetailsViewModel
{
    public Customer Customer { get; set; } = null!;
    public List<License> Licenses { get; set; } = [];
}
