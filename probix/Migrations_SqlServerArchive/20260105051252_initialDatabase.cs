using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class initialDatabase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "areas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    name_bn = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    content_key = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    serial_no = table.Column<int>(type: "int", nullable: false),
                    image_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    city_id = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_areas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "branches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    address = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "cities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    name_bn = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    content_key = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    image_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    district_id = table.Column<int>(type: "int", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "client_information",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    full_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    office_address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    gender = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    occupation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    company_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    designation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    govt_id = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    passport_no = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    email = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    phone = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    alternative_phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    overseas_country = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    date_of_birth = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_client_information", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "conversation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    is_group = table.Column<bool>(type: "bit", nullable: false),
                    name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_conversation", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "departments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_departments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "developer_company",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    name_bn = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    serial_no = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_developer_company", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "lead_source",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    serial_no = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lead_source", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "measurement_units",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    short_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    name_bn = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    short_name_bn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    for_Land = table.Column<bool>(type: "bit", nullable: false),
                    is_default = table.Column<bool>(type: "bit", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_measurement_units", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "menu_group",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    serial_no = table.Column<int>(type: "int", nullable: false),
                    icon = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    content_key = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_menu_group", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "product_image_video",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    property_id = table.Column<int>(type: "int", nullable: false),
                    media_type = table.Column<int>(type: "int", nullable: false),
                    url = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    sort = table.Column<int>(type: "int", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_image_video", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "property_type",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    property_category = table.Column<int>(type: "int", nullable: false),
                    is_land = table.Column<bool>(type: "bit", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_type", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "user_otp",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    phone = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    otp = table.Column<int>(type: "int", nullable: false),
                    expiry_time = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_otp", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "zones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    name_bn = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    serial_no = table.Column<int>(type: "int", nullable: false),
                    image_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    area_id = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    phone = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    img_url = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    email = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    password = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    is_super = table.Column<bool>(type: "bit", nullable: true),
                    ConversationId = table.Column<int>(type: "int", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.Id);
                    table.ForeignKey(
                        name: "FK_users_conversation_ConversationId",
                        column: x => x.ConversationId,
                        principalTable: "conversation",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    access_level = table.Column<int>(type: "int", nullable: false),
                    department_id = table.Column<int>(type: "int", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_roles_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "leads",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    client_id = table.Column<int>(type: "int", nullable: false),
                    ClientType = table.Column<int>(type: "int", nullable: true),
                    source_id = table.Column<int>(type: "int", nullable: false),
                    affiliate_name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    affiliate_phone = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    comment = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_leads_client_information_client_id",
                        column: x => x.client_id,
                        principalTable: "client_information",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_leads_lead_source_source_id",
                        column: x => x.source_id,
                        principalTable: "lead_source",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "menus",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    serial_no = table.Column<int>(type: "int", nullable: false),
                    icon = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    content_key = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    is_menu = table.Column<bool>(type: "bit", nullable: false),
                    route = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    is_parent = table.Column<bool>(type: "bit", nullable: false),
                    parent_id = table.Column<int>(type: "int", nullable: false),
                    group_id = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_menus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_menus_menu_group_group_id",
                        column: x => x.group_id,
                        principalTable: "menu_group",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "client_opportunity",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    client_id = table.Column<int>(type: "int", nullable: false),
                    purpose = table.Column<int>(type: "int", nullable: false),
                    product_type = table.Column<int>(type: "int", nullable: false),
                    property_type_id = table.Column<int>(type: "int", nullable: false),
                    city_id = table.Column<int>(type: "int", nullable: false),
                    area_id = table.Column<int>(type: "int", nullable: false),
                    zone = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    min_size = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    max_size = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    measurement_unit_id = table.Column<int>(type: "int", nullable: true),
                    facing = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    min_budget = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    max_budget = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    bed_room = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    bath_room = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    balcony = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    parking = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    servant_room = table.Column<bool>(type: "bit", nullable: true),
                    servant_bath = table.Column<bool>(type: "bit", nullable: true),
                    titas_gas = table.Column<bool>(type: "bit", nullable: true),
                    construction_status = table.Column<int>(type: "int", nullable: true),
                    is_bachelor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    family_member = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    time_of_rent = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_client_opportunity", x => x.Id);
                    table.ForeignKey(
                        name: "FK_client_opportunity_areas_area_id",
                        column: x => x.area_id,
                        principalTable: "areas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_client_opportunity_cities_city_id",
                        column: x => x.city_id,
                        principalTable: "cities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_client_opportunity_client_information_client_id",
                        column: x => x.client_id,
                        principalTable: "client_information",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_client_opportunity_measurement_units_measurement_unit_id",
                        column: x => x.measurement_unit_id,
                        principalTable: "measurement_units",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_client_opportunity_property_type_property_type_id",
                        column: x => x.property_type_id,
                        principalTable: "property_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "message",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    conversation_id = table.Column<int>(type: "int", nullable: false),
                    sender_id = table.Column<int>(type: "int", nullable: false),
                    content = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_message", x => x.Id);
                    table.ForeignKey(
                        name: "FK_message_conversation_conversation_id",
                        column: x => x.conversation_id,
                        principalTable: "conversation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_message_users_sender_id",
                        column: x => x.sender_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_connection",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    connection_id = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    device_info = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    last_seen = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_connection", x => x.Id);
                    table.ForeignKey(
                        name: "FK_user_connection_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_basic_info",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    referrer = table.Column<int>(type: "int", nullable: true),
                    referrer_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    referrer_phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    seller_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    seller_phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    purpose = table.Column<int>(type: "int", nullable: false),
                    product_type = table.Column<int>(type: "int", nullable: false, defaultValue: 2),
                    property_type_id = table.Column<int>(type: "int", nullable: false),
                    city_id = table.Column<int>(type: "int", nullable: false),
                    area_id = table.Column<int>(type: "int", nullable: false),
                    zone_id = table.Column<int>(type: "int", nullable: false),
                    road = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    house_no = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    asking_price = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    service_charge = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ownership_type = table.Column<int>(type: "int", nullable: true),
                    size = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    measurement_unit_id = table.Column<int>(type: "int", nullable: true),
                    land_size = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    land_mou_unit_id = table.Column<int>(type: "int", nullable: false),
                    facing = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    road_size = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    bed_room = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    bath_room = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    balcony = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    parking = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    servant_room = table.Column<bool>(type: "bit", nullable: true),
                    servant_bath = table.Column<bool>(type: "bit", nullable: true),
                    titas_gas = table.Column<bool>(type: "bit", nullable: true),
                    building_storied = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    available_floor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    available_unit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    handover_year = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    unit_per_floor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    construction_status = table.Column<int>(type: "int", nullable: true),
                    developer_id = table.Column<int>(type: "int", nullable: true),
                    is_occupied = table.Column<bool>(type: "bit", nullable: true),
                    registration_status = table.Column<int>(type: "int", nullable: true),
                    dc_id = table.Column<int>(type: "int", nullable: false),
                    branch_id = table.Column<int>(type: "int", nullable: false),
                    role_id = table.Column<int>(type: "int", nullable: false),
                    remarks = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_basic_info", x => x.Id);
                    table.ForeignKey(
                        name: "FK_product_basic_info_areas_area_id",
                        column: x => x.area_id,
                        principalTable: "areas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_basic_info_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_basic_info_cities_city_id",
                        column: x => x.city_id,
                        principalTable: "cities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_basic_info_developer_company_developer_id",
                        column: x => x.developer_id,
                        principalTable: "developer_company",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_product_basic_info_measurement_units_measurement_unit_id",
                        column: x => x.measurement_unit_id,
                        principalTable: "measurement_units",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_product_basic_info_property_type_property_type_id",
                        column: x => x.property_type_id,
                        principalTable: "property_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_basic_info_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_basic_info_users_dc_id",
                        column: x => x.dc_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_basic_info_zones_zone_id",
                        column: x => x.zone_id,
                        principalTable: "zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_roles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    role_id = table.Column<int>(type: "int", nullable: false),
                    branch_id = table.Column<int>(type: "int", nullable: true),
                    assign_by = table.Column<int>(type: "int", nullable: false),
                    assign_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_roles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_user_roles_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_user_roles_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_roles_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "menu_permission",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    is_read = table.Column<bool>(type: "bit", nullable: false),
                    is_write = table.Column<bool>(type: "bit", nullable: false),
                    is_delete = table.Column<bool>(type: "bit", nullable: false),
                    is_print = table.Column<bool>(type: "bit", nullable: false),
                    role_id = table.Column<int>(type: "int", nullable: false),
                    menu_id = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_menu_permission", x => x.Id);
                    table.ForeignKey(
                        name: "FK_menu_permission_menus_menu_id",
                        column: x => x.menu_id,
                        principalTable: "menus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_menu_permission_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "message_attachment",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    message_id = table.Column<int>(type: "int", nullable: false),
                    file_url = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    file_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    file_size = table.Column<long>(type: "bigint", nullable: false),
                    content_type = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_message_attachment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_message_attachment_message_message_id",
                        column: x => x.message_id,
                        principalTable: "message",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "message_read_receipt",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    message_id = table.Column<int>(type: "int", nullable: false),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    read_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_message_read_receipt", x => x.Id);
                    table.ForeignKey(
                        name: "FK_message_read_receipt_message_message_id",
                        column: x => x.message_id,
                        principalTable: "message",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_feature",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    property_id = table.Column<int>(type: "int", nullable: false),
                    terrace = table.Column<bool>(type: "bit", nullable: false),
                    planter = table.Column<bool>(type: "bit", nullable: false),
                    lobby_in_building = table.Column<bool>(type: "bit", nullable: false),
                    double_giazed_windows = table.Column<bool>(type: "bit", nullable: false),
                    central_air_con = table.Column<bool>(type: "bit", nullable: false),
                    electricity_backup = table.Column<bool>(type: "bit", nullable: false),
                    flooring = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    elevator_in_building = table.Column<bool>(type: "bit", nullable: false),
                    no_of_elevator = table.Column<int>(type: "int", maxLength: 50, nullable: false),
                    service_elevator = table.Column<bool>(type: "bit", nullable: false),
                    furnished = table.Column<bool>(type: "bit", nullable: false),
                    twenty_four_hour_help_desk = table.Column<bool>(type: "bit", nullable: false),
                    prayer_room = table.Column<bool>(type: "bit", nullable: false),
                    other_rooms = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    waiting_area = table.Column<bool>(type: "bit", nullable: false),
                    storage_area = table.Column<bool>(type: "bit", nullable: false),
                    community_space = table.Column<bool>(type: "bit", nullable: false),
                    business_center = table.Column<bool>(type: "bit", nullable: false),
                    conference_room = table.Column<bool>(type: "bit", nullable: false),
                    intercom = table.Column<bool>(type: "bit", nullable: false),
                    atm_facilities = table.Column<bool>(type: "bit", nullable: false),
                    other_facilities = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    barbeque_area = table.Column<bool>(type: "bit", nullable: false),
                    day_care_center = table.Column<bool>(type: "bit", nullable: false),
                    first_aid_medical_center = table.Column<bool>(type: "bit", nullable: false),
                    gym = table.Column<bool>(type: "bit", nullable: false),
                    lawn_or_garden = table.Column<bool>(type: "bit", nullable: false),
                    swimming_pool = table.Column<bool>(type: "bit", nullable: false),
                    steam_room = table.Column<bool>(type: "bit", nullable: false),
                    jacuzzi = table.Column<bool>(type: "bit", nullable: false),
                    sports_area = table.Column<bool>(type: "bit", nullable: false),
                    nearby_schools = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    nearby_hospitals = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    nearby_shopping_mall = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    airport_distance = table.Column<int>(type: "int", maxLength: 50, nullable: false),
                    nearby_public_transport = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    other_nearby_places = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    pet_policy = table.Column<bool>(type: "bit", nullable: false),
                    maintenance_staff = table.Column<bool>(type: "bit", nullable: false),
                    canteen = table.Column<bool>(type: "bit", nullable: false),
                    laundry = table.Column<bool>(type: "bit", nullable: false),
                    cleaning_services = table.Column<bool>(type: "bit", nullable: false),
                    interior = table.Column<bool>(type: "bit", nullable: false),
                    cctv_security = table.Column<bool>(type: "bit", nullable: false),
                    fire_exit = table.Column<bool>(type: "bit", nullable: false),
                    fire_extenguisher = table.Column<bool>(type: "bit", nullable: false),
                    fire_hose = table.Column<bool>(type: "bit", nullable: false),
                    sprinkler = table.Column<bool>(type: "bit", nullable: false),
                    guard = table.Column<bool>(type: "bit", nullable: false),
                    visitor_log = table.Column<bool>(type: "bit", nullable: false),
                    fire_alarm = table.Column<bool>(type: "bit", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_feature", x => x.Id);
                    table.ForeignKey(
                        name: "FK_product_feature_product_basic_info_property_id",
                        column: x => x.property_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_follow_up",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    property_id = table.Column<int>(type: "int", nullable: false),
                    follow_up_type = table.Column<int>(type: "int", nullable: false),
                    follow_up_date = table.Column<long>(type: "bigint", nullable: false),
                    is_completed = table.Column<bool>(type: "bit", nullable: false),
                    completed_note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    url = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    remarks = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_follow_up", x => x.Id);
                    table.ForeignKey(
                        name: "FK_product_follow_up_product_basic_info_property_id",
                        column: x => x.property_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_onboard_activity",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    product_id = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    visited_at = table.Column<long>(type: "bigint", nullable: true),
                    is_published = table.Column<bool>(type: "bit", nullable: true),
                    remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_onboard_activity", x => x.Id);
                    table.ForeignKey(
                        name: "FK_product_onboard_activity_product_basic_info_product_id",
                        column: x => x.product_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_price",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    property_id = table.Column<int>(type: "int", nullable: false),
                    offer_price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    bottom_price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    commission_percent = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    commission_fixed = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    commission_amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    property_channel = table.Column<int>(type: "int", nullable: false),
                    company_name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    contact_person = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    contact_phone_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    agreement_upload = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_price", x => x.Id);
                    table.ForeignKey(
                        name: "FK_product_price_product_basic_info_property_id",
                        column: x => x.property_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "areas",
                columns: new[] { "Id", "city_id", "content_key", "created_at", "created_by", "image_url", "name", "name_bn", "serial_no", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 1, "area_bashundhara", 0L, 0, "https://propertyindexbd.com/property-index-back-end/public/uploads/65b4e16776af8.jpg", "Bashundhara", "বসুন্ধরা", 1, null, null },
                    { 2, 1, "area_uttara", 0L, 0, "https://propertyindexbd.com/property-index-back-end/public/uploads/65b4e65e02c57.jpg", "Uttara", "উত্তরা", 3, null, null },
                    { 3, 1, "area_gulshan", 0L, 0, "https://propertyindexbd.com/property-index-back-end/public/uploads/65b8e2f012fb3.jpg", "Gulshan", "গুলশান", 2, null, null }
                });

            migrationBuilder.InsertData(
                table: "branches",
                columns: new[] { "Id", "address", "created_at", "created_by", "name", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, "Uttara, Dhaka", 0L, 0, "Uttara", null, null },
                    { 2, "Rupayan Shopping Square, Unit-E7 (Lift-7),\r\nPlot-C2, Block-G, Bashundhara R/A, Dhaka, Bangladesh", 0L, 0, "Bashundhara", null, null }
                });

            migrationBuilder.InsertData(
                table: "cities",
                columns: new[] { "Id", "content_key", "created_at", "created_by", "district_id", "image_url", "name", "name_bn", "updated_at", "updated_by" },
                values: new object[] { 1, "city_dhaka", 0L, 0, null, "https://images.pexels.com/photos/34043522/pexels-photo-34043522.jpeg", "Dhaka", "ঢাকা", null, null });

            migrationBuilder.InsertData(
                table: "departments",
                columns: new[] { "Id", "created_at", "created_by", "name", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 0L, 0, "Administration", null, null },
                    { 2, 0L, 0, "Sales", null, null },
                    { 3, 0L, 0, "Product", null, null },
                    { 4, 0L, 0, "Marketing", null, null },
                    { 5, 0L, 0, "IT", null, null },
                    { 6, 0L, 0, "Executive Management", null, null }
                });

            migrationBuilder.InsertData(
                table: "developer_company",
                columns: new[] { "Id", "created_at", "created_by", "name", "name_bn", "serial_no", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 0L, 0, "JBS HOLDINGS LIMITED", "জেবিএস হোল্ডিংস লিমিটেড", 1, null, null },
                    { 2, 0L, 0, "JCX Developments Ltd.", "জেসিএক্স ডেভেলপমেন্টস লিমিটেড", 2, null, null },
                    { 3, 0L, 0, "JAPASTY COMPANY LTD.", "জাপাসটি কোম্পানি লিমিটেড", 3, null, null },
                    { 4, 0L, 0, "Doyel Development Properties Ltd", "দোয়েল ডেভেলপমেন্ট প্রপার্টিজ লিমিটেড", 4, null, null },
                    { 5, 0L, 0, "Asset Developments & Holdings Ltd", "অ্যাসেট ডেভেলপমেন্টস অ্যান্ড হোল্ডিংস লিমিটেড", 5, null, null },
                    { 6, 0L, 0, "The Structural Engineers Limited", "দ্য স্ট্রাকচারাল ইঞ্জিনিয়ার্স লিমিটেড", 6, null, null },
                    { 7, 0L, 0, "Basic Builders Limited", "বেসিক বিল্ডার্স লিমিটেড", 7, null, null },
                    { 8, 0L, 0, "Mybd Developments", "মাইবিডি ডেভেলপমেন্টস", 8, null, null },
                    { 9, 0L, 0, "Sheltech (Pvt.) Ltd.", "শেলটেক (প্রাঃ) লিমিটেড", 9, null, null },
                    { 10, 0L, 0, "Building technology & ideas ltd - bti", "বিল্ডিং টেকনোলজি এন্ড আইডিয়াস লিমিটেড - বিটিআই", 10, null, null },
                    { 11, 0L, 0, "Shanta Holdings", "শান্তা হোল্ডিংস", 11, null, null },
                    { 12, 0L, 0, "Reliance Holdings Ltd.", "রিলায়েন্স হোল্ডিংস লিমিটেড", 12, null, null }
                });

            migrationBuilder.InsertData(
                table: "lead_source",
                columns: new[] { "Id", "created_at", "created_by", "name", "serial_no", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 0L, 0, "Facebook", 1, null, null },
                    { 2, 0L, 0, "Bikroy", 2, null, null },
                    { 3, 0L, 0, "WhatsApp", 3, null, null },
                    { 4, 0L, 0, "Incomming Call", 4, null, null },
                    { 5, 0L, 0, "YouTube", 5, null, null },
                    { 6, 0L, 0, "Website", 6, null, null },
                    { 7, 0L, 0, "LinkedIn", 7, null, null },
                    { 8, 0L, 0, "In House", 8, null, null },
                    { 9, 0L, 0, "Existint Client", 9, null, null },
                    { 10, 0L, 0, "Reference", 10, null, null },
                    { 11, 0L, 0, "Offline Marketing", 11, null, null },
                    { 12, 0L, 0, "News Paper", 12, null, null },
                    { 13, 0L, 0, "Instagram", 13, null, null },
                    { 14, 0L, 0, "SMS Marketing", 14, null, null }
                });

            migrationBuilder.InsertData(
                table: "measurement_units",
                columns: new[] { "Id", "created_at", "created_by", "for_Land", "is_default", "name", "name_bn", "short_name", "short_name_bn", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 0L, 0, true, true, "Katha", "কাঠা", "Katha", "কাঠা", null, null },
                    { 2, 0L, 0, false, false, "Bigha", "বিঘা", "Bigha", "বিঘা", null, null },
                    { 3, 0L, 0, false, false, "Decimal", "শতক", "Dec", "শতক", null, null },
                    { 4, 0L, 0, false, false, "Acre", "একর", "Acre", "একর", null, null },
                    { 5, 0L, 0, false, false, "Hectare", "হেক্টর", "Ha", "হেক্টর", null, null },
                    { 6, 0L, 0, false, false, "Square Meter", "বর্গমিটার", "m²", "বর্গমিটার", null, null },
                    { 7, 0L, 0, false, true, "Square Feet", "বর্গফুট", "sqft", "বর্গফুট", null, null },
                    { 8, 0L, 0, false, false, "Square Meter", "বর্গমিটার", "sqm", "বর্গমিটার", null, null },
                    { 9, 0L, 0, false, false, "Square Yard", "বর্গগজ", "sqyd", "বর্গগজ", null, null }
                });

            migrationBuilder.InsertData(
                table: "property_type",
                columns: new[] { "Id", "created_at", "created_by", "is_land", "name", "property_category", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 0L, 0, true, "Land", 1, null, null },
                    { 2, 0L, 0, true, "Land", 2, null, null },
                    { 3, 0L, 0, false, "Flat", 1, null, null },
                    { 4, 0L, 0, false, "Flat", 2, null, null },
                    { 5, 0L, 0, false, "Building", 1, null, null },
                    { 6, 0L, 0, false, "Building", 2, null, null },
                    { 8, 0L, 0, false, "Room", 1, null, null },
                    { 10, 0L, 0, false, "Penthouse", 1, null, null },
                    { 11, 0L, 0, false, "Duplex", 1, null, null },
                    { 12, 0L, 0, false, "Duplex", 2, null, null },
                    { 13, 0L, 0, false, "Triplex", 1, null, null },
                    { 14, 0L, 0, false, "Triplex", 2, null, null },
                    { 15, 0L, 0, false, "Plazas", 1, null, null },
                    { 16, 0L, 0, false, "Plazas", 2, null, null },
                    { 17, 0L, 0, false, "Space", 2, null, null },
                    { 18, 0L, 0, false, "Office", 2, null, null },
                    { 19, 0L, 0, false, "Warehouse", 2, null, null },
                    { 20, 0L, 0, false, "Factory", 2, null, null }
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "Id", "access_level", "created_at", "created_by", "department_id", "name", "updated_at", "updated_by" },
                values: new object[] { 1, 100, 0L, 0, null, "Super Admin", null, null });

            migrationBuilder.InsertData(
                table: "users",
                columns: new[] { "Id", "ConversationId", "created_at", "created_by", "email", "img_url", "is_super", "name", "password", "phone", "updated_at", "updated_by" },
                values: new object[] { 1, null, 0L, 0, "pi.probix@gmail.com", null, true, "Super Admin", "1234@", "01911562317", null, null });

            migrationBuilder.InsertData(
                table: "zones",
                columns: new[] { "Id", "area_id", "created_at", "created_by", "image_url", "name", "name_bn", "serial_no", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 1, 0L, 0, null, "Block A", "ব্লক এ", 1, null, null },
                    { 2, 1, 0L, 0, null, "Block B", "ব্লক বি", 2, null, null },
                    { 3, 1, 0L, 0, null, "Block C", "ব্লক সি", 3, null, null },
                    { 4, 1, 0L, 0, null, "Block D", "ব্লক ডি", 4, null, null },
                    { 5, 1, 0L, 0, null, "Block E", "ব্লক ই", 5, null, null },
                    { 6, 1, 0L, 0, null, "Block F", "ব্লক এফ", 6, null, null },
                    { 7, 1, 0L, 0, null, "Block G", "ব্লক জি", 7, null, null },
                    { 8, 1, 0L, 0, null, "Block H", "ব্লক এইচ", 8, null, null },
                    { 9, 1, 0L, 0, null, "Block I", "ব্লক আই", 9, null, null },
                    { 10, 1, 0L, 0, null, "Block J", "ব্লক জে", 10, null, null },
                    { 11, 1, 0L, 0, null, "Block K", "ব্লক কে", 11, null, null },
                    { 12, 1, 0L, 0, null, "Block L", "ব্লক এল", 12, null, null },
                    { 13, 1, 0L, 0, null, "Block M", "ব্লক এম", 13, null, null },
                    { 14, 1, 0L, 0, null, "Block N", "ব্লক এন", 14, null, null },
                    { 15, 1, 0L, 0, null, "Block O", "ব্লক ও", 15, null, null },
                    { 16, 1, 0L, 0, null, "Block P", "ব্লক পি", 16, null, null },
                    { 17, 2, 0L, 0, null, "Sector 1", "সেক্টর ১", 1, null, null },
                    { 18, 2, 0L, 0, null, "Sector 2", "সেক্টর ২", 2, null, null },
                    { 19, 2, 0L, 0, null, "Sector 3", "সেক্টর ৩", 3, null, null },
                    { 20, 2, 0L, 0, null, "Sector 4", "সেক্টর ৪", 4, null, null },
                    { 21, 2, 0L, 0, null, "Sector 5", "সেক্টর ৫", 5, null, null },
                    { 22, 2, 0L, 0, null, "Sector 6", "সেক্টর ৬", 6, null, null },
                    { 23, 2, 0L, 0, null, "Sector 7", "সেক্টর ৭", 7, null, null },
                    { 25, 2, 0L, 0, null, "Sector 9", "সেক্টর ৯", 9, null, null },
                    { 26, 2, 0L, 0, null, "Sector 10", "সেক্টর ১০", 10, null, null },
                    { 27, 2, 0L, 0, null, "Sector 11", "সেক্টর ১১", 11, null, null },
                    { 28, 2, 0L, 0, null, "Sector 12", "সেক্টর ১২", 12, null, null },
                    { 29, 2, 0L, 0, null, "Sector 13", "সেক্টর ১৩", 13, null, null },
                    { 30, 2, 0L, 0, null, "Sector 14", "সেক্টর ১৪", 14, null, null },
                    { 31, 2, 0L, 0, null, "Sector 16", "সেক্টর ১৫", 15, null, null },
                    { 32, 2, 0L, 0, null, "Sector 15", "সেক্টর ১৬", 16, null, null },
                    { 33, 3, 0L, 0, null, "Gulsan 1", "গুলশান ১", 1, null, null },
                    { 34, 3, 0L, 0, null, "Gulsan 2", "গুলশান ২", 2, null, null },
                    { 35, 3, 0L, 0, null, "North Gulsan", "নর্থ গুলশান", 3, null, null }
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "Id", "access_level", "created_at", "created_by", "department_id", "name", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 2, 100, 0L, 0, 1, "Managing Director", null, null },
                    { 3, 100, 0L, 0, 1, "Head of Operation", null, null },
                    { 4, 1, 0L, 0, 2, "Sales Advisor", null, null },
                    { 5, 2, 0L, 0, 2, "Sales Manager", null, null },
                    { 6, 3, 0L, 0, 2, "Head of Sales", null, null },
                    { 7, 1, 0L, 0, 3, "Data Collector", null, null },
                    { 8, 2, 0L, 0, 3, "Product Advisor", null, null },
                    { 9, 3, 0L, 0, 3, "Product Manager", null, null },
                    { 10, 4, 0L, 0, 3, "QC Supervisor", null, null },
                    { 11, 5, 0L, 0, 3, "Head of Product", null, null },
                    { 12, 1, 0L, 0, 4, "Customer Care Executive", null, null },
                    { 13, 2, 0L, 0, 4, "Marketing Executive", null, null },
                    { 14, 3, 0L, 0, 4, "Marketing Manager", null, null }
                });

            migrationBuilder.InsertData(
                table: "user_roles",
                columns: new[] { "Id", "assign_at", "assign_by", "branch_id", "role_id", "updated_at", "updated_by", "user_id" },
                values: new object[] { 1, 0L, 0, null, 1, null, null, 1 });

            migrationBuilder.CreateIndex(
                name: "IX_areas_content_key",
                table: "areas",
                column: "content_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cities_content_key",
                table: "cities",
                column: "content_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_client_information_phone",
                table: "client_information",
                column: "phone",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_client_opportunity_area_id",
                table: "client_opportunity",
                column: "area_id");

            migrationBuilder.CreateIndex(
                name: "IX_client_opportunity_city_id",
                table: "client_opportunity",
                column: "city_id");

            migrationBuilder.CreateIndex(
                name: "IX_client_opportunity_client_id",
                table: "client_opportunity",
                column: "client_id");

            migrationBuilder.CreateIndex(
                name: "IX_client_opportunity_measurement_unit_id",
                table: "client_opportunity",
                column: "measurement_unit_id");

            migrationBuilder.CreateIndex(
                name: "IX_client_opportunity_property_type_id",
                table: "client_opportunity",
                column: "property_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_developer_company_name",
                table: "developer_company",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_lead_source_name",
                table: "lead_source",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_leads_client_id",
                table: "leads",
                column: "client_id");

            migrationBuilder.CreateIndex(
                name: "IX_leads_source_id",
                table: "leads",
                column: "source_id");

            migrationBuilder.CreateIndex(
                name: "IX_menu_group_content_key",
                table: "menu_group",
                column: "content_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_menu_group_name",
                table: "menu_group",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_menu_permission_menu_id",
                table: "menu_permission",
                column: "menu_id");

            migrationBuilder.CreateIndex(
                name: "IX_menu_permission_role_id",
                table: "menu_permission",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_menus_content_key",
                table: "menus",
                column: "content_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_menus_group_id",
                table: "menus",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "IX_menus_name",
                table: "menus",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_message_conversation_id",
                table: "message",
                column: "conversation_id");

            migrationBuilder.CreateIndex(
                name: "IX_message_sender_id",
                table: "message",
                column: "sender_id");

            migrationBuilder.CreateIndex(
                name: "IX_message_attachment_message_id",
                table: "message_attachment",
                column: "message_id");

            migrationBuilder.CreateIndex(
                name: "IX_message_read_receipt_message_id",
                table: "message_read_receipt",
                column: "message_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_area_id",
                table: "product_basic_info",
                column: "area_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_branch_id",
                table: "product_basic_info",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_city_id",
                table: "product_basic_info",
                column: "city_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_dc_id",
                table: "product_basic_info",
                column: "dc_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_developer_id",
                table: "product_basic_info",
                column: "developer_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_measurement_unit_id",
                table: "product_basic_info",
                column: "measurement_unit_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_property_type_id",
                table: "product_basic_info",
                column: "property_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_role_id",
                table: "product_basic_info",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_zone_id",
                table: "product_basic_info",
                column: "zone_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_feature_property_id",
                table: "product_feature",
                column: "property_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_follow_up_property_id",
                table: "product_follow_up",
                column: "property_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_onboard_activity_product_id",
                table: "product_onboard_activity",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_price_property_id",
                table: "product_price",
                column: "property_id");

            migrationBuilder.CreateIndex(
                name: "IX_roles_department_id",
                table: "roles",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_connection_user_id",
                table: "user_connection",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_otp_phone",
                table: "user_otp",
                column: "phone",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_branch_id",
                table: "user_roles",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_role_id",
                table: "user_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_user_id",
                table: "user_roles",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_users_ConversationId",
                table: "users",
                column: "ConversationId");

            migrationBuilder.CreateIndex(
                name: "IX_users_email",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_phone",
                table: "users",
                column: "phone",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "client_opportunity");

            migrationBuilder.DropTable(
                name: "leads");

            migrationBuilder.DropTable(
                name: "menu_permission");

            migrationBuilder.DropTable(
                name: "message_attachment");

            migrationBuilder.DropTable(
                name: "message_read_receipt");

            migrationBuilder.DropTable(
                name: "product_feature");

            migrationBuilder.DropTable(
                name: "product_follow_up");

            migrationBuilder.DropTable(
                name: "product_image_video");

            migrationBuilder.DropTable(
                name: "product_onboard_activity");

            migrationBuilder.DropTable(
                name: "product_price");

            migrationBuilder.DropTable(
                name: "user_connection");

            migrationBuilder.DropTable(
                name: "user_otp");

            migrationBuilder.DropTable(
                name: "user_roles");

            migrationBuilder.DropTable(
                name: "client_information");

            migrationBuilder.DropTable(
                name: "lead_source");

            migrationBuilder.DropTable(
                name: "menus");

            migrationBuilder.DropTable(
                name: "message");

            migrationBuilder.DropTable(
                name: "product_basic_info");

            migrationBuilder.DropTable(
                name: "menu_group");

            migrationBuilder.DropTable(
                name: "areas");

            migrationBuilder.DropTable(
                name: "branches");

            migrationBuilder.DropTable(
                name: "cities");

            migrationBuilder.DropTable(
                name: "developer_company");

            migrationBuilder.DropTable(
                name: "measurement_units");

            migrationBuilder.DropTable(
                name: "property_type");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "zones");

            migrationBuilder.DropTable(
                name: "departments");

            migrationBuilder.DropTable(
                name: "conversation");
        }
    }
}
