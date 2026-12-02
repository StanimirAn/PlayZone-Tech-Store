using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SprintOneStore.Data;
using SprintOneStore.Models;
using SprintOneStore.Services;
using Xunit;

namespace SprintOneStore.Tests;

public class SqlCheckoutTests
{
    [Fact]
    public async Task OnlyOneBuyerCanOrderTheLastUnit()
    {
        var database = $"PlayZoneSprint1_QA_{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<StoreDbContext>()
            .UseSqlServer($@"Server=(localdb)\MSSQLLocalDB;Database={database};Integrated Security=true;TrustServerCertificate=true")
            .Options;
        await using var db = new StoreDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var buyer = new User { Id = Guid.NewGuid(), UserName = "Buyer" };
            var product = new Product { Name = "Mouse", Sku = "LAST", UnitPrice = 30,
                StockQuantity = 1, Category = new Category { Name = "Mice" } };
            db.AddRange(buyer, product);
            await db.SaveChangesAsync();

            var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            async Task<bool> BuyAsync()
            {
                await using var checkout = new StoreDbContext(options);
                await start.Task;
                try
                {
                    await new OrderService(checkout, new DiscountService(checkout))
                        .PlaceOrderAsync(buyer.Id, [new CheckoutLine(product.Id, 1)], null);
                    return true;
                }
                catch (ValidationException) { return false; }
                catch (Exception ex) when (ex.GetBaseException() is SqlException { Number: 1205 })
                {
                    return false; // SQL Server rolled back the losing transaction.
                }
            }

            var purchases = new[] { BuyAsync(), BuyAsync() };
            start.SetResult();
            var results = await Task.WhenAll(purchases);
            Assert.Single(results, success => success);
            Assert.Equal(0, await db.Products.Select(p => p.StockQuantity).SingleAsync());
            Assert.Equal(30m, await db.Orders.Select(o => o.Total).SingleAsync());
            Assert.Equal(1, await db.OrderItems.Select(i => i.Quantity).SingleAsync());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
