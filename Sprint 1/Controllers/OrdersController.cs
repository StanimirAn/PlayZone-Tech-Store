using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SprintOneStore.Data;
using SprintOneStore.Models;
using SprintOneStore.Services;

namespace SprintOneStore.Controllers;

[Authorize]
public sealed class OrdersController(StoreDbContext db, UserManager<User> users, IOrderService orders) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Checkout(CancellationToken cancellationToken)
    {
        var cart = CartSession.Load(HttpContext.Session);
        var products = await db.Products.AsNoTracking().Where(p => cart.Items.Select(i => i.ProductId).Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);
        if (CartSession.Refresh(cart, products))
        {
            CartSession.Save(HttpContext.Session, cart);
            TempData["CartNotice"] = "Your cart was updated with current prices and stock.";
        }
        return View(new CheckoutViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        var cart = CartSession.Load(HttpContext.Session);
        try
        {
            var order = await orders.PlaceOrderAsync(user.Id,
                cart.Items.Select(i => new CheckoutLine(i.ProductId, i.Quantity)).ToArray(), model.PromoCode, cancellationToken);
            CartSession.Clear(HttpContext.Session);
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }
        catch (ValidationException e) { ModelState.AddModelError(string.Empty, e.Message); return View(model); }
        catch (DbUpdateConcurrencyException) { ModelState.AddModelError(string.Empty, "Stock or promotion availability changed. Refresh your cart and try again."); return View(model); }
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        return View(await db.Orders.AsNoTracking().Where(o => o.UserId == user.Id).OrderByDescending(o => o.CreatedAt).ToListAsync(cancellationToken));
    }

    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        var order = await db.Orders.AsNoTracking().Include(o => o.Items).ThenInclude(i => i.Product).Include(o => o.PromoCode)
            .SingleOrDefaultAsync(o => o.Id == id && o.UserId == user.Id, cancellationToken);
        return order is null ? NotFound() : View(order);
    }
}
