using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddTextOverrides : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "text_overrides",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    @namespace = table.Column<string>(name: "namespace", type: "nvarchar(60)", maxLength: 60, nullable: false),
                    text_key = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    value_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    value_bn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_text_overrides", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_text_overrides_namespace_text_key",
                table: "text_overrides",
                columns: new[] { "namespace", "text_key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "text_overrides");
        }
    }
}
