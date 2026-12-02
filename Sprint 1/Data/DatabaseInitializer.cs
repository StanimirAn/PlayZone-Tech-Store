using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SprintOneStore.Models;

namespace SprintOneStore.Data;

public static class DatabaseInitializer
{
    public static async Task SeedAsync(StoreDbContext db, RoleManager<Role> roles, UserManager<User> users,
        string? adminEmail, string? adminPassword, CancellationToken cancellationToken = default)
    {
        foreach (var roleName in new[] { "Customer", "Admin" })
            if (!await roles.RoleExistsAsync(roleName))
                Ensure(await roles.CreateAsync(new Role(roleName)));

        if (!await db.Categories.AnyAsync(cancellationToken))
        {
            db.Categories.AddRange(
                new Category { Name = "Keyboards", Description = "Gaming and mechanical keyboards" },
                new Category { Name = "Mice", Description = "Gaming mice and accessories" },
                new Category { Name = "Headsets", Description = "Gaming headsets" });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Products.AnyAsync(cancellationToken))
        {
            var categories = await db.Categories.ToDictionaryAsync(c => c.Name, cancellationToken);
            db.Products.AddRange(
                new Product { Name = "PlayZone Mechanical Keyboard", Sku = "PZ-KEY-001", Description = "Compact mechanical gaming keyboard.", UnitPrice = 79.99m, StockQuantity = 12, CategoryId = categories["Keyboards"].Id },
                new Product { Name = "PlayZone Precision Mouse", Sku = "PZ-MOU-001", Description = "Lightweight wired gaming mouse.", UnitPrice = 39.99m, StockQuantity = 20, CategoryId = categories["Mice"].Id },
                new Product { Name = "PlayZone Stereo Headset", Sku = "PZ-HS-001", Description = "Over-ear headset with a flexible microphone.", UnitPrice = 59.99m, StockQuantity = 8, CategoryId = categories["Headsets"].Id });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.PromoCodes.AnyAsync(cancellationToken))
        {
            db.PromoCodes.Add(new PromoCode
            {
                Code = "WELCOME10", DiscountType = DiscountType.Percentage, Value = 10,
                StartsAt = DateTimeOffset.UtcNow.AddDays(-1), ExpiresAt = DateTimeOffset.UtcNow.AddYears(1),
                IsActive = true, MaxRedemptions = 100
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword)
            && await users.FindByEmailAsync(adminEmail) is null)
        {
            var admin = new User { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true, DisplayName = "Development Admin" };
            Ensure(await users.CreateAsync(admin, adminPassword));
            Ensure(await users.AddToRolesAsync(admin, ["Admin", "Customer"]));
        }
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
