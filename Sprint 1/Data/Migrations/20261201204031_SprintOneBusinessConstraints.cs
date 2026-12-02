using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoreSprint1.Data.Migrations
{
    /// <inheritdoc />
    public partial class SprintOneBusinessConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "EmailIndex",
                table: "AspNetUsers");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "PromoCodes",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                collation: "Latin1_General_100_CI_AS",
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Review_Rating",
                table: "Reviews",
                sql: "[Rating] BETWEEN 1 AND 5");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Promo_Dates",
                table: "PromoCodes",
                sql: "[StartsAt] IS NULL OR [ExpiresAt] IS NULL OR [ExpiresAt] > [StartsAt]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Promo_Minimum",
                table: "PromoCodes",
                sql: "[MinimumOrderAmount] IS NULL OR [MinimumOrderAmount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Promo_Redemptions",
                table: "PromoCodes",
                sql: "[RedeemedCount] >= 0 AND ([MaxRedemptions] IS NULL OR ([MaxRedemptions] > 0 AND [RedeemedCount] <= [MaxRedemptions]))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Promo_Value",
                table: "PromoCodes",
                sql: "[Value] > 0 AND ([DiscountType] <> 0 OR [Value] <= 100)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Product_StockQuantity",
                table: "Products",
                sql: "[StockQuantity] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Product_UnitPrice",
                table: "Products",
                sql: "[UnitPrice] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Order_Totals",
                table: "Orders",
                sql: "[Subtotal] >= 0 AND [DiscountAmount] >= 0 AND [Total] >= 0 AND [DiscountAmount] <= [Subtotal] AND [Total] = [Subtotal] - [DiscountAmount]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderItem_Quantity",
                table: "OrderItems",
                sql: "[Quantity] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrderItem_UnitPrice",
                table: "OrderItems",
                sql: "[UnitPriceAtPurchase] > 0");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail",
                unique: true,
                filter: "[NormalizedEmail] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Review_Rating",
                table: "Reviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Promo_Dates",
                table: "PromoCodes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Promo_Minimum",
                table: "PromoCodes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Promo_Redemptions",
                table: "PromoCodes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Promo_Value",
                table: "PromoCodes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Product_StockQuantity",
                table: "Products");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Product_UnitPrice",
                table: "Products");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Order_Totals",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderItem_Quantity",
                table: "OrderItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrderItem_UnitPrice",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "EmailIndex",
                table: "AspNetUsers");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "PromoCodes",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32,
                oldCollation: "Latin1_General_100_CI_AS");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");
        }
    }
}
