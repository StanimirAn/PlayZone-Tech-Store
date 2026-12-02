using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SprintOneStore.Data;

namespace SprintOneStore.Controllers;

public sealed class ProductsController(StoreDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? search, Guid? categoryId, CancellationToken cancellationToken)
    {
        var query = db.Products.AsNoTracking().Include(p => p.Category).Where(p => p.IsActive);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(p => p.Name.Contains(search) || p.Sku.Contains(search));
        if (categoryId.HasValue) query = query.Where(p => p.CategoryId == categoryId.Value);
        ViewBag.Categories = await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);
        ViewBag.Search = search;
        ViewBag.CategoryId = categoryId;
        return View(await query.OrderBy(p => p.Name).ToListAsync(cancellationToken));
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking().Include(p => p.Category).Include(p => p.Reviews)
            .ThenInclude(r => r.User).SingleOrDefaultAsync(p => p.Id == id && p.IsActive, cancellationToken);
        return product is null ? NotFound() : View(product);
    }
}
