using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SprintOneStore.Data;
using SprintOneStore.Models;
using SprintOneStore.Services;
using Xunit;

namespace SprintOneStore.Tests;

public sealed class StoreBusinessTests
{
    private static StoreDbContext CreateDb() => new(new DbContextOptionsBuilder<StoreDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
        .Options);

    [Fact]
    public void CartAddCombinesSameProductAndComputesSubtotal()
    {
        var cart = new ShoppingCart(); var product = new Product { Name = "Keyboard", Sku = "K1", UnitPrice = 19.99m, StockQuantity = 4 };
        var service = new ShoppingCartService();
        service.Add(cart, product, 1); service.Add(cart, product, 2);
        Assert.Single(cart.Items); Assert.Equal(3, cart.ItemCount); Assert.Equal(59.97m, cart.Subtotal);
    }

    [Fact]
    public void CartRejectsInactiveAndOverstockProducts()
    {
        var service = new ShoppingCartService(); var cart = new ShoppingCart();
        var inactive = new Product { Name = "Old", Sku = "OLD", UnitPrice = 10, StockQuantity = 2, IsActive = false };
        var active = new Product { Name = "Mouse", Sku = "M1", UnitPrice = 10, StockQuantity = 1 };
        Assert.Throws<ValidationException>(() => service.Add(cart, inactive));
        Assert.Throws<ValidationException>(() => service.Add(cart, active, 2));
        Assert.Empty(cart.Items);
    }

    [Fact]
    public void CartUpdateRemoveAndClearWork()
    {
        var service = new ShoppingCartService(); var cart = new ShoppingCart();
        var mouse = new Product { Name = "Mouse", Sku = "M2", UnitPrice = 5, StockQuantity = 8 };
        service.Add(cart, mouse); service.SetQuantity(cart, mouse, 4);
        Assert.Equal(20m, cart.Subtotal);
        service.Remove(cart, mouse.Id); Assert.Empty(cart.Items);
        service.Add(cart, mouse); service.Clear(cart); Assert.Empty(cart.Items);
    }

    [Fact]
    public void CartRefreshUsesCurrentNamePriceAndStockAndDropsUnavailableProducts()
    {
        var cart = new ShoppingCart();
        var available = new Product { Name = "Old keyboard", Sku = "OLD-K", UnitPrice = 20, StockQuantity = 4 };
        var unavailable = new Product { Name = "Removed mouse", Sku = "OLD-M", UnitPrice = 5, StockQuantity = 1 };
        new ShoppingCartService().Add(cart, available, 3);
        new ShoppingCartService().Add(cart, unavailable);
        var current = new Product { Id = available.Id, Name = "New keyboard", Sku = available.Sku, UnitPrice = 25, StockQuantity = 2 };

        Assert.True(CartSession.Refresh(cart, new Dictionary<Guid, Product> { [current.Id] = current }));
        var line = Assert.Single(cart.Items);
        Assert.Equal("New keyboard", line.ProductName);
        Assert.Equal(25m, line.UnitPrice);
        Assert.Equal(2, line.Quantity);
    }

    [Fact]
    public async Task RepositorySupportsCreateReadUpdateDelete()
    {
        await using var db = CreateDb(); var repository = new EfRepository<Category>(db);
        var category = new Category { Name = "Keyboards" };
        await repository.AddAsync(category);
        Assert.Equal("Keyboards", (await repository.GetByIdAsync(category.Id))!.Name);
        category.Name = "Mechanical keyboards"; await repository.UpdateAsync(category);
        Assert.Equal("Mechanical keyboards", (await repository.GetAllAsync()).Single().Name);
        Assert.True(await repository.DeleteAsync(category.Id));
        Assert.Null(await repository.GetByIdAsync(category.Id));
        Assert.False(await repository.DeleteAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task RepositorySupportsCrudForEveryRequiredEntity()
    {
        await using var db = CreateDb();
        await AssertCrud(db, new User { Id = Guid.NewGuid(), UserName = "user@test.local", Email = "user@test.local", DisplayName = "Before" },
            entity => entity.DisplayName = "After", entity => entity.DisplayName!);
        await AssertCrud(db, new Role("Customer") { Id = Guid.NewGuid() }, entity => entity.Name = "Buyer", entity => entity.Name!);
        await AssertCrud(db, new Product { Name = "Keyboard", Sku = "CRUD-KEY", UnitPrice = 40, StockQuantity = 4, CategoryId = Guid.NewGuid() },
            entity => entity.Name = "Updated keyboard", entity => entity.Name);
        await AssertCrud(db, new Category { Name = "Keyboards" }, entity => entity.Name = "Peripherals", entity => entity.Name);
        await AssertCrud(db, new Order { UserId = Guid.NewGuid(), PromoCodeSnapshot = "OLD" }, entity => entity.PromoCodeSnapshot = "NEW", entity => entity.PromoCodeSnapshot!);
        await AssertCrud(db, new OrderItem { OrderId = Guid.NewGuid(), ProductId = Guid.NewGuid(), Quantity = 1, UnitPriceAtPurchase = 40 },
            entity => entity.Quantity = 2, entity => entity.Quantity.ToString());
        await AssertCrud(db, new Review { UserId = Guid.NewGuid(), ProductId = Guid.NewGuid(), Rating = 5, Comment = "Before" }, entity => entity.Comment = "After", entity => entity.Comment!);
        await AssertCrud(db, new PromoCode { Code = "SAVE10", Value = 10 }, entity => entity.Code = "SAVE20", entity => entity.Code);
    }

    [Fact]
    public async Task RepositoryRejectsInvalidCatalogAndReviewInput()
    {
        await using var db = CreateDb();
        var products = new EfRepository<Product>(db);
        var reviews = new EfRepository<Review>(db);
        await Assert.ThrowsAsync<ValidationException>(() => products.AddAsync(new Product { Name = "", Sku = "", UnitPrice = 0, StockQuantity = -1 }));
        await Assert.ThrowsAsync<ValidationException>(() => reviews.AddAsync(new Review { Rating = 6, UserId = Guid.NewGuid(), ProductId = Guid.NewGuid() }));
        Assert.Empty(await db.Products.ToListAsync());
        Assert.Empty(await db.Reviews.ToListAsync());
        await Assert.ThrowsAsync<ValidationException>(() => new EfRepository<PromoCode>(db)
            .AddAsync(new PromoCode { Code = "BAD-101", Value = 101 }));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(5, true)]
    [InlineData(0, false)]
    [InlineData(6, false)]
    public async Task ReviewRatingMustBeBetweenOneAndFive(int rating, bool valid)
    {
        await using var db = CreateDb();
        var review = new Review { UserId = Guid.NewGuid(), ProductId = Guid.NewGuid(), Rating = rating };
        var repository = new EfRepository<Review>(db);
        if (valid) await repository.AddAsync(review);
        else await Assert.ThrowsAsync<ValidationException>(() => repository.AddAsync(review));
        Assert.Equal(valid, await db.Reviews.AnyAsync());
    }

    private static async Task AssertCrud<TEntity>(StoreDbContext db, TEntity entity,
        Action<TEntity> update, Func<TEntity, string> read) where TEntity : class
    {
        var id = (Guid)(typeof(TEntity).GetProperty("Id")?.GetValue(entity)
            ?? throw new InvalidOperationException($"{typeof(TEntity).Name} must expose a Guid Id."));
        var repository = new EfRepository<TEntity>(db);
        var initial = read(entity);
        await repository.AddAsync(entity);
        Assert.Equal(initial, read((await repository.GetByIdAsync(id))!));
        update(entity);
        await repository.UpdateAsync(entity);
        Assert.Equal(read(entity), read((await repository.GetByIdAsync(id))!));
        Assert.True(await repository.DeleteAsync(id));
        Assert.Null(await repository.GetByIdAsync(id));
    }

    [Theory]
    [InlineData(DiscountType.Percentage, 10, 200, 20)]
    [InlineData(DiscountType.FixedAmount, 40, 25, 25)]
    public async Task DiscountSupportsPercentageAndCappedFixedAmount(DiscountType type, decimal value, decimal subtotal, decimal expected)
    {
        await using var db = CreateDb();
        db.PromoCodes.Add(new PromoCode { Code = "WELCOME", DiscountType = type, Value = value,
            StartsAt = DateTimeOffset.UtcNow.AddDays(-1), ExpiresAt = DateTimeOffset.UtcNow.AddDays(1), MaxRedemptions = 5 });
        await db.SaveChangesAsync();
        var quote = await new DiscountService(db).CalculateAsync(" welcome ", subtotal, DateTimeOffset.UtcNow);
        Assert.Equal(expected, quote.DiscountAmount); Assert.NotNull(quote.PromoCode);
    }

    [Fact]
    public async Task DiscountRejectsExpiredAndUnderMinimumCodes()
    {
        await using var db = CreateDb();
        db.PromoCodes.AddRange(
            new PromoCode { Code = "OLD-CODE", Value = 10, StartsAt = DateTimeOffset.UtcNow.AddDays(-2), ExpiresAt = DateTimeOffset.UtcNow.AddDays(-1) },
            new PromoCode { Code = "MIN-CODE", Value = 10, MinimumOrderAmount = 100, StartsAt = DateTimeOffset.UtcNow.AddDays(-1), ExpiresAt = DateTimeOffset.UtcNow.AddDays(1) });
        await db.SaveChangesAsync(); var service = new DiscountService(db);
        await Assert.ThrowsAsync<ValidationException>(() => service.CalculateAsync("OLD-CODE", 200, DateTimeOffset.UtcNow));
        await Assert.ThrowsAsync<ValidationException>(() => service.CalculateAsync("MIN-CODE", 50, DateTimeOffset.UtcNow));
    }

    [Fact]
    public async Task DiscountRejectsInactiveFutureAndFullyRedeemedCodes()
    {
        await using var db = CreateDb();
        db.PromoCodes.AddRange(
            new PromoCode { Code = "INACTIVE", Value = 10, IsActive = false },
            new PromoCode { Code = "FUTURE", Value = 10, StartsAt = DateTimeOffset.UtcNow.AddDays(1) },
            new PromoCode { Code = "USED-UP", Value = 10, MaxRedemptions = 1, RedeemedCount = 1 });
        await db.SaveChangesAsync();
        var service = new DiscountService(db);
        await Assert.ThrowsAsync<ValidationException>(() => service.CalculateAsync("INACTIVE", 100, DateTimeOffset.UtcNow));
        await Assert.ThrowsAsync<ValidationException>(() => service.CalculateAsync("FUTURE", 100, DateTimeOffset.UtcNow));
        await Assert.ThrowsAsync<ValidationException>(() => service.CalculateAsync("USED-UP", 100, DateTimeOffset.UtcNow));
    }

    [Fact]
    public async Task OrderAppliesPromoAndRecordsRedemption()
    {
        await using var db = CreateDb();
        var user = new User { Id = Guid.NewGuid(), UserName = "promo-buyer@test.local", NormalizedUserName = "PROMO-BUYER@TEST.LOCAL" };
        var category = new Category { Name = "Controllers" };
        var product = new Product { Name = "Controller", Sku = "PROMO-ORDER", UnitPrice = 50, StockQuantity = 2, Category = category };
        var promo = new PromoCode { Code = "TAKE10", Value = 10, StartsAt = DateTimeOffset.UtcNow.AddDays(-1), ExpiresAt = DateTimeOffset.UtcNow.AddDays(1), MaxRedemptions = 3 };
        db.AddRange(user, category, product, promo);
        await db.SaveChangesAsync();

        var order = await new OrderService(db, new DiscountService(db))
            .PlaceOrderAsync(user.Id, [new CheckoutLine(product.Id, 1)], "take10");

        Assert.Equal(50m, order.Subtotal);
        Assert.Equal(5m, order.DiscountAmount);
        Assert.Equal(45m, order.Total);
        Assert.Equal("TAKE10", order.PromoCodeSnapshot);
        Assert.Equal(1, promo.RedeemedCount);
    }

    [Fact]
    public async Task OrderPersistsSnapshotAndDecrementsStock()
    {
        await using var db = CreateDb();
        var user = new User { Id = Guid.NewGuid(), UserName = "buyer@test.local", NormalizedUserName = "BUYER@TEST.LOCAL", Email = "buyer@test.local", NormalizedEmail = "BUYER@TEST.LOCAL" };
        var category = new Category { Name = "Mice" };
        var product = new Product { Name = "Precision Mouse", Sku = "M-ORDER", UnitPrice = 12.50m, StockQuantity = 3, Category = category };
        db.AddRange(user, category, product); await db.SaveChangesAsync();
        var orders = new OrderService(db, new DiscountService(db));
        product.UnitPrice = 15m; // The service must use the current catalog price, never a stale cart price.
        var order = await orders.PlaceOrderAsync(user.Id, [new CheckoutLine(product.Id, 2)]);
        Assert.Equal(1, product.StockQuantity); Assert.Equal(30m, order.Total);
        Assert.Equal(15m, order.Items.Single().UnitPriceAtPurchase);
    }

    [Fact]
    public async Task OrderRejectsInsufficientStockWithoutSavingAnOrder()
    {
        await using var db = CreateDb();
        var user = new User { Id = Guid.NewGuid(), UserName = "buyer2@test.local", NormalizedUserName = "BUYER2@TEST.LOCAL", Email = "buyer2@test.local", NormalizedEmail = "BUYER2@TEST.LOCAL" };
        var category = new Category { Name = "Headsets" };
        var product = new Product { Name = "Headset", Sku = "H-ORDER", UnitPrice = 20, StockQuantity = 1, Category = category };
        db.AddRange(user, category, product); await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ValidationException>(() => new OrderService(db, new DiscountService(db))
            .PlaceOrderAsync(user.Id, [new CheckoutLine(product.Id, 2)]));
        Assert.Equal(1, product.StockQuantity); Assert.Empty(await db.Orders.ToListAsync());
    }

    [Fact]
    public async Task OrderRejectsEmptyCartAndUnknownUser()
    {
        await using var db = CreateDb(); var service = new OrderService(db, new DiscountService(db));
        await Assert.ThrowsAsync<ValidationException>(() => service.PlaceOrderAsync(Guid.NewGuid(), []));
        await Assert.ThrowsAsync<ValidationException>(() => service.PlaceOrderAsync(Guid.NewGuid(), [new CheckoutLine(Guid.NewGuid(), 1)]));
        Assert.Empty(await db.Orders.ToListAsync());
    }
}
