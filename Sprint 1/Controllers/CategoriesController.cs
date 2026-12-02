using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SprintOneStore.Data;

namespace SprintOneStore.Controllers;

public sealed class CategoriesController(StoreDbContext db) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await db.Categories.AsNoTracking().Include(c => c.Products.Where(p => p.IsActive))
            .OrderBy(c => c.Name).ToListAsync(cancellationToken));
}
