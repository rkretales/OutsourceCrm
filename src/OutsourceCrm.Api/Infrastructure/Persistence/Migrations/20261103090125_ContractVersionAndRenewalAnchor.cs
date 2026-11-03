using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OutsourceCrm.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ContractVersionAndRenewalAnchor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "renewal_anchor",
                table: "contracts",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "contracts",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Existing contracts renew from the day after their current end date.
            migrationBuilder.Sql("UPDATE contracts SET renewal_anchor = end_date + 1 WHERE end_date IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "renewal_anchor",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "version",
                table: "contracts");
        }
    }
}
