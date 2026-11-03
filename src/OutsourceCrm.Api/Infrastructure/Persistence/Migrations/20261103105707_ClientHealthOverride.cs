using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OutsourceCrm.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ClientHealthOverride : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "health_override_colour",
                table: "clients",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "health_override_note",
                table: "clients",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "health_override_set_at",
                table: "clients",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "health_override_colour",
                table: "clients");

            migrationBuilder.DropColumn(
                name: "health_override_note",
                table: "clients");

            migrationBuilder.DropColumn(
                name: "health_override_set_at",
                table: "clients");
        }
    }
}
