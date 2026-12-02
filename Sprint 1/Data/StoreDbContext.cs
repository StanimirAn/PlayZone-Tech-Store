using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SprintOneStore.Models;

namespace SprintOneStore.Data;

public sealed class StoreDbContext : IdentityDbContext<User, Role, Guid>
{
    public StoreDbContext(DbContextOptions<StoreDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<PromoCode> PromoCodes => Set<PromoCode>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Product>().HasIndex(product => product.Sku).IsUnique();
        builder.Entity<User>().HasIndex(user => user.NormalizedEmail).IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");
        builder.Entity<Category>().HasIndex(category => category.Name).IsUnique();
        builder.Entity<PromoCode>().Property(code => code.Code).HasMaxLength(32).UseCollation("Latin1_General_100_CI_AS");
        builder.Entity<PromoCode>().HasIndex(code => code.Code).IsUnique();
        builder.Entity<Product>().Property(product => product.UnitPrice).HasPrecision(10, 2);
        builder.Entity<Order>().Property(order => order.Subtotal).HasPrecision(10, 2);
        builder.Entity<Order>().Property(order => order.DiscountAmount).HasPrecision(10, 2);
        builder.Entity<Order>().Property(order => order.Total).HasPrecision(10, 2);
        builder.Entity<OrderItem>().Property(item => item.UnitPriceAtPurchase).HasPrecision(10, 2);
        builder.Entity<PromoCode>().Property(code => code.Value).HasPrecision(10, 2);
        builder.Entity<PromoCode>().Property(code => code.MinimumOrderAmount).HasPrecision(10, 2);
        builder.Entity<Product>().Property(product => product.RowVersion).IsRowVersion();
        builder.Entity<PromoCode>().Property(code => code.RowVersion).IsRowVersion();

        builder.Entity<Product>().ToTable(table =>
        {
            table.HasCheckConstraint("CK_Product_UnitPrice", "[UnitPrice] > 0");
            table.HasCheckConstraint("CK_Product_StockQuantity", "[StockQuantity] >= 0");
        });
        builder.Entity<OrderItem>().ToTable(table =>
        {
            table.HasCheckConstraint("CK_OrderItem_Quantity", "[Quantity] > 0");
            table.HasCheckConstraint("CK_OrderItem_UnitPrice", "[UnitPriceAtPurchase] > 0");
        });
        builder.Entity<Review>().ToTable(table => table.HasCheckConstraint("CK_Review_Rating", "[Rating] BETWEEN 1 AND 5"));
        builder.Entity<PromoCode>().ToTable(table =>
        {
            table.HasCheckConstraint("CK_Promo_DiscountType", "[DiscountType] IN (0, 1)");
            table.HasCheckConstraint("CK_Promo_Value", "[Value] > 0 AND ([DiscountType] <> 0 OR [Value] <= 100)");
            table.HasCheckConstraint("CK_Promo_Redemptions", "[RedeemedCount] >= 0 AND ([MaxRedemptions] IS NULL OR ([MaxRedemptions] > 0 AND [RedeemedCount] <= [MaxRedemptions]))");
            table.HasCheckConstraint("CK_Promo_Minimum", "[MinimumOrderAmount] IS NULL OR [MinimumOrderAmount] >= 0");
            table.HasCheckConstraint("CK_Promo_Dates", "[StartsAt] IS NULL OR [ExpiresAt] IS NULL OR [ExpiresAt] > [StartsAt]");
        });
        builder.Entity<Order>().ToTable(table =>
        {
            table.HasCheckConstraint("CK_Order_Totals", "[Subtotal] >= 0 AND [DiscountAmount] >= 0 AND [Total] >= 0 AND [DiscountAmount] <= [Subtotal] AND [Total] = [Subtotal] - [DiscountAmount]");
            table.HasCheckConstraint("CK_Order_Status", "[Status] BETWEEN 0 AND 5");
        });

        builder.Entity<Product>().HasOne(product => product.Category).WithMany(category => category.Products)
            .HasForeignKey(product => product.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Order>().HasOne(order => order.User).WithMany(user => user.Orders)
            .HasForeignKey(order => order.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Order>().HasOne(order => order.PromoCode).WithMany(code => code.Orders)
            .HasForeignKey(order => order.PromoCodeId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<OrderItem>().HasOne(item => item.Order).WithMany(order => order.Items)
            .HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<OrderItem>().HasOne(item => item.Product).WithMany(product => product.OrderItems)
            .HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Review>().HasOne(review => review.User).WithMany(user => user.Reviews)
            .HasForeignKey(review => review.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Review>().HasOne(review => review.Product).WithMany(product => product.Reviews)
            .HasForeignKey(review => review.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
