#nullable enable

using global::Modular.Web.Infrastructure.Persistence;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Modular.Web.Core.Licensing;

namespace Modular.Web.LicenseGenerator.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Administrator")]
public sealed class PlansController(LicenseGeneratorDbContext dbContext) : Controller
{
    // GET: /Admin/Plans
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var plans = await dbContext.Plans
            .OrderBy(p => p.Price)
            .ToListAsync(cancellationToken);

        return View(plans);
    }

    // GET: /Admin/Plans/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View(new PlanEditModel());
    }

    // POST: /Admin/Plans/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PlanEditModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var plan = new Plan(
            id: Guid.NewGuid(),
            name: model.Name,
            code: model.Code,
            price: model.Price,
            durationDays: model.DurationDays,
            description: model.Description
        );

        dbContext.Plans.Add(plan);
        await dbContext.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Plans/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var plan = await dbContext.Plans.FindAsync(new object[] { id }, cancellationToken);
        if (plan == null)
        {
            return NotFound();
        }

        var model = new PlanEditModel
        {
            Id = plan.Id,
            Name = plan.Name,
            Code = plan.Code,
            Price = plan.Price,
            DurationDays = plan.DurationDays,
            Description = plan.Description,
            IsActive = plan.IsActive
        };

        return View(model);
    }

    // POST: /Admin/Plans/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, PlanEditModel model, CancellationToken cancellationToken)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var plan = await dbContext.Plans.FindAsync(new object[] { id }, cancellationToken);
        if (plan == null)
        {
            return NotFound();
        }

        plan.Update(model.Name, model.Code, model.Price, model.DurationDays, model.Description, model.IsActive);
        await dbContext.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Plans/Toggle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(Guid id, CancellationToken cancellationToken)
    {
        var plan = await dbContext.Plans.FindAsync(new object[] { id }, cancellationToken);
        if (plan != null)
        {
            // به‌روزرسانی وضعیت فعال/غیرفعال از طریق متد اختصاصی دامنه یا وضعیت‌دهی مستقیم
            plan.Update(plan.Name, plan.Code, plan.Price, plan.DurationDays, plan.Description, !plan.IsActive);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        return RedirectToAction(nameof(Index));
    }
}

public sealed class PlanEditModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationDays { get; set; } = 365;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
