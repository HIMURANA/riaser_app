using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddPropertySubmissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "public_description",
                table: "product_basic_info",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "property_submissions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    code = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    source = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    level = table.Column<int>(type: "int", nullable: false),
                    completion_score = table.Column<int>(type: "int", nullable: false),
                    name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    phone = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    phone_key = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    whatsapp = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    email = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true),
                    preferred_contact = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: true),
                    purpose = table.Column<int>(type: "int", nullable: true),
                    property_type_id = table.Column<int>(type: "int", nullable: true),
                    city_id = table.Column<int>(type: "int", nullable: true),
                    area_id = table.Column<int>(type: "int", nullable: true),
                    location_text = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    latitude = table.Column<decimal>(type: "decimal(9,6)", nullable: true),
                    longitude = table.Column<decimal>(type: "decimal(9,6)", nullable: true),
                    size = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    measurement_unit_id = table.Column<int>(type: "int", nullable: true),
                    price = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    price_negotiable = table.Column<bool>(type: "bit", nullable: true),
                    bedrooms = table.Column<int>(type: "int", nullable: true),
                    bathrooms = table.Column<int>(type: "int", nullable: true),
                    balconies = table.Column<int>(type: "int", nullable: true),
                    floor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    facing = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    condition = table.Column<int>(type: "int", nullable: true),
                    ownership_type = table.Column<int>(type: "int", nullable: true),
                    description = table.Column<string>(type: "nvarchar(max)", maxLength: 4000, nullable: true),
                    amenities = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ai_assisted = table.Column<bool>(type: "bit", nullable: false),
                    assigned_to = table.Column<int>(type: "int", nullable: true),
                    priority = table.Column<int>(type: "int", nullable: false),
                    next_action_at = table.Column<long>(type: "bigint", nullable: true),
                    rejected_reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    is_possible_duplicate = table.Column<bool>(type: "bit", nullable: false),
                    duplicate_reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    duplicate_of_id = table.Column<int>(type: "int", nullable: true),
                    converted_product_id = table.Column<int>(type: "int", nullable: true),
                    client_hash = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_submissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_property_submissions_areas_area_id",
                        column: x => x.area_id,
                        principalTable: "areas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_property_submissions_cities_city_id",
                        column: x => x.city_id,
                        principalTable: "cities",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_property_submissions_measurement_units_measurement_unit_id",
                        column: x => x.measurement_unit_id,
                        principalTable: "measurement_units",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_property_submissions_product_basic_info_converted_product_id",
                        column: x => x.converted_product_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_property_submissions_property_type_property_type_id",
                        column: x => x.property_type_id,
                        principalTable: "property_type",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_property_submissions_users_assigned_to",
                        column: x => x.assigned_to,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "property_submission_history",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    submission_id = table.Column<int>(type: "int", nullable: false),
                    type = table.Column<int>(type: "int", nullable: false),
                    from_status = table.Column<int>(type: "int", nullable: true),
                    to_status = table.Column<int>(type: "int", nullable: true),
                    note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    next_action_at = table.Column<long>(type: "bigint", nullable: true),
                    related_user_id = table.Column<int>(type: "int", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_submission_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_property_submission_history_property_submissions_submission_id",
                        column: x => x.submission_id,
                        principalTable: "property_submissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "property_submission_images",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    submission_id = table.Column<int>(type: "int", nullable: false),
                    file_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    original_name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    content_type = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    sort = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_submission_images", x => x.Id);
                    table.ForeignKey(
                        name: "FK_property_submission_images_property_submissions_submission_id",
                        column: x => x.submission_id,
                        principalTable: "property_submissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_property_submission_history_submission_id",
                table: "property_submission_history",
                column: "submission_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submission_images_submission_id",
                table: "property_submission_images",
                column: "submission_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_area_id",
                table: "property_submissions",
                column: "area_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_assigned_to",
                table: "property_submissions",
                column: "assigned_to");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_city_id",
                table: "property_submissions",
                column: "city_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_code",
                table: "property_submissions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_converted_product_id",
                table: "property_submissions",
                column: "converted_product_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_created_at",
                table: "property_submissions",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_measurement_unit_id",
                table: "property_submissions",
                column: "measurement_unit_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_phone_key",
                table: "property_submissions",
                column: "phone_key");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_property_type_id",
                table: "property_submissions",
                column: "property_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_status",
                table: "property_submissions",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "property_submission_history");

            migrationBuilder.DropTable(
                name: "property_submission_images");

            migrationBuilder.DropTable(
                name: "property_submissions");

            migrationBuilder.DropColumn(
                name: "public_description",
                table: "product_basic_info");
        }
    }
}
