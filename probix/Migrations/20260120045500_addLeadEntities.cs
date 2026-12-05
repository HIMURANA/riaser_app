using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class addLeadEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_client_opportunity_areas_area_id",
                table: "client_opportunity");

            migrationBuilder.DropForeignKey(
                name: "FK_client_opportunity_cities_city_id",
                table: "client_opportunity");

            migrationBuilder.DropForeignKey(
                name: "FK_client_opportunity_client_information_client_id",
                table: "client_opportunity");

            migrationBuilder.DropForeignKey(
                name: "FK_client_opportunity_measurement_units_measurement_unit_id",
                table: "client_opportunity");

            migrationBuilder.DropForeignKey(
                name: "FK_client_opportunity_property_type_property_type_id",
                table: "client_opportunity");

            migrationBuilder.DropPrimaryKey(
                name: "PK_client_opportunity",
                table: "client_opportunity");

            migrationBuilder.DropIndex(
                name: "IX_client_opportunity_client_id",
                table: "client_opportunity");

            migrationBuilder.DropColumn(
                name: "client_id",
                table: "client_opportunity");

            migrationBuilder.RenameTable(
                name: "client_opportunity",
                newName: "client_requirment");

            migrationBuilder.RenameIndex(
                name: "IX_client_opportunity_property_type_id",
                table: "client_requirment",
                newName: "IX_client_requirment_property_type_id");

            migrationBuilder.RenameIndex(
                name: "IX_client_opportunity_measurement_unit_id",
                table: "client_requirment",
                newName: "IX_client_requirment_measurement_unit_id");

            migrationBuilder.RenameIndex(
                name: "IX_client_opportunity_city_id",
                table: "client_requirment",
                newName: "IX_client_requirment_city_id");

            migrationBuilder.RenameIndex(
                name: "IX_client_opportunity_area_id",
                table: "client_requirment",
                newName: "IX_client_requirment_area_id");

            migrationBuilder.AddColumn<int>(
                name: "client_requirement_id",
                table: "leads",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<bool>(
                name: "is_bachelor",
                table: "client_requirment",
                type: "bit",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_client_requirment",
                table: "client_requirment",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "lead_activities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    lead_id = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    activity_at = table.Column<long>(type: "bigint", nullable: true),
                    price_match = table.Column<long>(type: "bigint", nullable: true),
                    offered_price = table.Column<long>(type: "bigint", nullable: true),
                    products = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    token_amount = table.Column<long>(type: "bigint", nullable: true),
                    remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lead_activities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_lead_activities_leads_lead_id",
                        column: x => x.lead_id,
                        principalTable: "leads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_leads_client_requirement_id",
                table: "leads",
                column: "client_requirement_id");

            migrationBuilder.CreateIndex(
                name: "IX_lead_activities_lead_id",
                table: "lead_activities",
                column: "lead_id");

            migrationBuilder.AddForeignKey(
                name: "FK_client_requirment_areas_area_id",
                table: "client_requirment",
                column: "area_id",
                principalTable: "areas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_client_requirment_cities_city_id",
                table: "client_requirment",
                column: "city_id",
                principalTable: "cities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_client_requirment_measurement_units_measurement_unit_id",
                table: "client_requirment",
                column: "measurement_unit_id",
                principalTable: "measurement_units",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_client_requirment_property_type_property_type_id",
                table: "client_requirment",
                column: "property_type_id",
                principalTable: "property_type",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_leads_client_requirment_client_requirement_id",
                table: "leads",
                column: "client_requirement_id",
                principalTable: "client_requirment",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_client_requirment_areas_area_id",
                table: "client_requirment");

            migrationBuilder.DropForeignKey(
                name: "FK_client_requirment_cities_city_id",
                table: "client_requirment");

            migrationBuilder.DropForeignKey(
                name: "FK_client_requirment_measurement_units_measurement_unit_id",
                table: "client_requirment");

            migrationBuilder.DropForeignKey(
                name: "FK_client_requirment_property_type_property_type_id",
                table: "client_requirment");

            migrationBuilder.DropForeignKey(
                name: "FK_leads_client_requirment_client_requirement_id",
                table: "leads");

            migrationBuilder.DropTable(
                name: "lead_activities");

            migrationBuilder.DropIndex(
                name: "IX_leads_client_requirement_id",
                table: "leads");

            migrationBuilder.DropPrimaryKey(
                name: "PK_client_requirment",
                table: "client_requirment");

            migrationBuilder.DropColumn(
                name: "client_requirement_id",
                table: "leads");

            migrationBuilder.RenameTable(
                name: "client_requirment",
                newName: "client_opportunity");

            migrationBuilder.RenameIndex(
                name: "IX_client_requirment_property_type_id",
                table: "client_opportunity",
                newName: "IX_client_opportunity_property_type_id");

            migrationBuilder.RenameIndex(
                name: "IX_client_requirment_measurement_unit_id",
                table: "client_opportunity",
                newName: "IX_client_opportunity_measurement_unit_id");

            migrationBuilder.RenameIndex(
                name: "IX_client_requirment_city_id",
                table: "client_opportunity",
                newName: "IX_client_opportunity_city_id");

            migrationBuilder.RenameIndex(
                name: "IX_client_requirment_area_id",
                table: "client_opportunity",
                newName: "IX_client_opportunity_area_id");

            migrationBuilder.AlterColumn<string>(
                name: "is_bachelor",
                table: "client_opportunity",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "client_id",
                table: "client_opportunity",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddPrimaryKey(
                name: "PK_client_opportunity",
                table: "client_opportunity",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_client_opportunity_client_id",
                table: "client_opportunity",
                column: "client_id");

            migrationBuilder.AddForeignKey(
                name: "FK_client_opportunity_areas_area_id",
                table: "client_opportunity",
                column: "area_id",
                principalTable: "areas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_client_opportunity_cities_city_id",
                table: "client_opportunity",
                column: "city_id",
                principalTable: "cities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_client_opportunity_client_information_client_id",
                table: "client_opportunity",
                column: "client_id",
                principalTable: "client_information",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_client_opportunity_measurement_units_measurement_unit_id",
                table: "client_opportunity",
                column: "measurement_unit_id",
                principalTable: "measurement_units",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_client_opportunity_property_type_property_type_id",
                table: "client_opportunity",
                column: "property_type_id",
                principalTable: "property_type",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
