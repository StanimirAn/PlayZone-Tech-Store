using System.Text.Json;
using SprintOneStore.Models;

namespace SprintOneStore.Services;

public static class CartSession
{
    private const string SessionKey = "PlayZone.Cart.v1";

    public static ShoppingCart Load(ISession session)
    {
        var stored = session.GetString(SessionKey);
        if (string.IsNullOrWhiteSpace(stored)) return new ShoppingCart();
        try
        {
            var data = JsonSerializer.Deserialize<CartState>(stored);
            var cart = new ShoppingCart();
            foreach (var line in data?.Items ?? [])
                cart.Items.Add(new CartLine { ProductId = line.ProductId, ProductName = line.ProductName, Quantity = line.Quantity, UnitPrice = line.UnitPrice });
            return cart;
        }
        catch (JsonException)
        {
            session.Remove(SessionKey);
            return new ShoppingCart();
        }
    }

    public static void Save(ISession session, ShoppingCart cart) => session.SetString(SessionKey,
        JsonSerializer.Serialize(new CartState(cart.Items.Select(i => new CartStateLine(i.ProductId, i.ProductName, i.Quantity, i.UnitPrice)).ToArray())));

    public static bool Refresh(ShoppingCart cart, IReadOnlyDictionary<Guid, Product> products)
    {
        var changed = false;
        foreach (var line in cart.Items.ToArray())
        {
            if (!products.TryGetValue(line.ProductId, out var product) || !product.IsActive || product.StockQuantity <= 0)
            {
                cart.Items.Remove(line);
                changed = true;
                continue;
            }

            if (line.Quantity > product.StockQuantity)
            {
                line.Quantity = product.StockQuantity;
                changed = true;
            }
            if (line.UnitPrice != product.UnitPrice || line.ProductName != product.Name) changed = true;
            line.UnitPrice = product.UnitPrice;
            line.ProductName = product.Name;
        }
        return changed;
    }

    public static void Clear(ISession session) => session.Remove(SessionKey);

    private sealed record CartState(CartStateLine[] Items);
    private sealed record CartStateLine(Guid ProductId, string ProductName, int Quantity, decimal UnitPrice);
}
