using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddLeadRegistration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "lead_registration",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    lead_id = table.Column<int>(type: "int", nullable: false),
                    lead_activity_id = table.Column<int>(type: "int", nullable: false),
                    product_id = table.Column<int>(type: "int", nullable: false),
                    seller_id = table.Column<int>(type: "int", nullable: false),
                    registration_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    commission_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    registered_at = table.Column<long>(type: "bigint", nullable: false),
                    remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lead_registration", x => x.Id);
                    table.ForeignKey(
                        name: "FK_lead_registration_lead_activities_lead_activity_id",
                        column: x => x.lead_activity_id,
                        principalTable: "lead_activities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_lead_registration_leads_lead_id",
                        column: x => x.lead_id,
                        principalTable: "leads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_lead_registration_product_basic_info_product_id",
                        column: x => x.product_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_lead_registration_lead_activity_id",
                table: "lead_registration",
                column: "lead_activity_id");

            migrationBuilder.CreateIndex(
                name: "IX_lead_registration_lead_id",
                table: "lead_registration",
                column: "lead_id");

            migrationBuilder.CreateIndex(
                name: "IX_lead_registration_product_id",
                table: "lead_registration",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_lead_registration_registered_at",
                table: "lead_registration",
                column: "registered_at");

            migrationBuilder.CreateIndex(
                name: "IX_lead_registration_seller_id",
                table: "lead_registration",
                column: "seller_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "lead_registration");
        }
    }
}
