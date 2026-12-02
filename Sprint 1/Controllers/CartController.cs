using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SprintOneStore.Data;
using SprintOneStore.Models;
using SprintOneStore.Services;

namespace SprintOneStore.Controllers;

public sealed class CartController(StoreDbContext db, IShoppingCartService carts) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var cart = CartSession.Load(HttpContext.Session);
        var products = await db.Products.AsNoTracking().Where(p => cart.Items.Select(i => i.ProductId).Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);
        if (CartSession.Refresh(cart, products))
        {
            CartSession.Save(HttpContext.Session, cart);
            TempData["CartNotice"] = "Your cart was updated with current prices and stock.";
        }
        return View(new CartViewModel { Items = cart.Items.ToArray() });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(Guid productId, int quantity = 1, CancellationToken cancellationToken = default)
    {
        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == productId && p.IsActive, cancellationToken);
        if (product is null) return NotFound();
        var cart = CartSession.Load(HttpContext.Session);
        try { carts.Add(cart, product, quantity); }
        catch (ValidationException e) { TempData["CartError"] = e.Message; return RedirectToAction("Details", "Products", new { id = productId }); }
        CartSession.Save(HttpContext.Session, cart);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Remove(Guid productId)
    {
        var cart = CartSession.Load(HttpContext.Session);
        carts.Remove(cart, productId);
        CartSession.Save(HttpContext.Session, cart);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(Guid productId, int quantity, CancellationToken cancellationToken)
    {
        var cart = CartSession.Load(HttpContext.Session);
        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == productId && p.IsActive, cancellationToken);
        if (product is null) { carts.Remove(cart, productId); TempData["CartError"] = "A product is no longer available and was removed."; }
        else
        {
            try { carts.SetQuantity(cart, product, quantity); }
            catch (Exception e) when (e is ValidationException or KeyNotFoundException) { TempData["CartError"] = e.Message; }
        }
        CartSession.Save(HttpContext.Session, cart);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        CartSession.Clear(HttpContext.Session);
        return RedirectToAction(nameof(Index));
    }
}
