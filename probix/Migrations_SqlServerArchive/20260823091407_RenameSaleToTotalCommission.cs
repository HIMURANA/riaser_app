using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class RenameSaleToTotalCommission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "sale_price",
                table: "sale");

            migrationBuilder.DropColumn(
                name: "purchase_cost",
                table: "sale");

            migrationBuilder.DropColumn(
                name: "gross_profit",
                table: "sale");

            migrationBuilder.RenameColumn(
                name: "net_profit",
                table: "sale",
                newName: "net_commission");

            migrationBuilder.RenameColumn(
                name: "net_profit_base",
                table: "sale_commission_entry",
                newName: "net_commission_base");

            migrationBuilder.AddColumn<decimal>(
                name: "total_commission",
                table: "sale",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "total_commission",
                table: "sale");

            migrationBuilder.RenameColumn(
                name: "net_commission_base",
                table: "sale_commission_entry",
                newName: "net_profit_base");

            migrationBuilder.RenameColumn(
                name: "net_commission",
                table: "sale",
                newName: "net_profit");

            migrationBuilder.AddColumn<decimal>(
                name: "gross_profit",
                table: "sale",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "purchase_cost",
                table: "sale",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "sale_price",
                table: "sale",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }
    }
}
