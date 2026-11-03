using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OutsourceCrm.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ClientDeclinedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "client_declined_at",
                table: "applications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql("UPDATE applications SET client_declined_at = stage_changed_at WHERE reason = 'Declined by client';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "client_declined_at",
                table: "applications");
        }
    }
}
