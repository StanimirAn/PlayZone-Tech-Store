using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StoreSprint1.Data.Migrations
{
    /// <inheritdoc />
    public partial class SprintOneStatusAndDiscountTypeChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_Promo_DiscountType",
                table: "PromoCodes",
                sql: "[DiscountType] IN (0, 1)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Order_Status",
                table: "Orders",
                sql: "[Status] BETWEEN 0 AND 5");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Promo_DiscountType",
                table: "PromoCodes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Order_Status",
                table: "Orders");
        }
    }
}
