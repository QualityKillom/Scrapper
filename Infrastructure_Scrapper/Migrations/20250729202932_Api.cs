using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure_Scrapper.Migrations
{
    /// <inheritdoc />
    public partial class Api : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "default_reference_links",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    site_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    url = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_default_reference_links", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reference_links_for_case",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    site_name = table.Column<string>(type: "text", nullable: false),
                    url = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reference_links_for_case", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reference_links_for_cpu",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    site_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    url = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reference_links_for_cpu", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reference_links_for_gpu",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    site_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    url = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reference_links_for_gpu", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reference_links_for_motherboard",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    site_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    url = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reference_links_for_motherboard", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reference_links_for_pc_cooling_system",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    site_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    url = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reference_links_for_pc_cooling_system", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reference_links_for_psu",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    site_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    url = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reference_links_for_psu", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reference_links_for_ram",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    site_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    url = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reference_links_for_ram", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "reference_links_for_storage_device",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    site_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    url = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reference_links_for_storage_device", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "idx_default_reference_links_is_active",
                table: "default_reference_links",
                column: "is_active")
                .Annotation("Npgsql:IndexInclude", new[] { "Id", "site_name", "url" });

            migrationBuilder.CreateIndex(
                name: "idx_reference_links_case_is_active",
                table: "reference_links_for_case",
                column: "is_active")
                .Annotation("Npgsql:IndexInclude", new[] { "Id", "site_name", "url" });

            migrationBuilder.CreateIndex(
                name: "idx_reference_links_cpu_is_active",
                table: "reference_links_for_cpu",
                column: "is_active")
                .Annotation("Npgsql:IndexInclude", new[] { "Id", "site_name", "url" });

            migrationBuilder.CreateIndex(
                name: "idx_reference_links_gpu_is_active",
                table: "reference_links_for_gpu",
                column: "is_active")
                .Annotation("Npgsql:IndexInclude", new[] { "Id", "site_name", "url" });

            migrationBuilder.CreateIndex(
                name: "idx_reference_links_motherboard_is_active",
                table: "reference_links_for_motherboard",
                column: "is_active")
                .Annotation("Npgsql:IndexInclude", new[] { "Id", "site_name", "url" });

            migrationBuilder.CreateIndex(
                name: "idx_reference_links_pc_cooling_system_is_active",
                table: "reference_links_for_pc_cooling_system",
                column: "is_active")
                .Annotation("Npgsql:IndexInclude", new[] { "Id", "site_name", "url" });

            migrationBuilder.CreateIndex(
                name: "idx_reference_links_psu_is_active",
                table: "reference_links_for_psu",
                column: "is_active")
                .Annotation("Npgsql:IndexInclude", new[] { "Id", "site_name", "url" });

            migrationBuilder.CreateIndex(
                name: "idx_reference_links_ram_is_active",
                table: "reference_links_for_ram",
                column: "is_active")
                .Annotation("Npgsql:IndexInclude", new[] { "Id", "site_name", "url" });

            migrationBuilder.CreateIndex(
                name: "idx_reference_links_storage_device_is_active",
                table: "reference_links_for_storage_device",
                column: "is_active")
                .Annotation("Npgsql:IndexInclude", new[] { "Id", "site_name", "url" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "default_reference_links");

            migrationBuilder.DropTable(
                name: "reference_links_for_case");

            migrationBuilder.DropTable(
                name: "reference_links_for_cpu");

            migrationBuilder.DropTable(
                name: "reference_links_for_gpu");

            migrationBuilder.DropTable(
                name: "reference_links_for_motherboard");

            migrationBuilder.DropTable(
                name: "reference_links_for_pc_cooling_system");

            migrationBuilder.DropTable(
                name: "reference_links_for_psu");

            migrationBuilder.DropTable(
                name: "reference_links_for_ram");

            migrationBuilder.DropTable(
                name: "reference_links_for_storage_device");
        }
    }
}
