using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OutsourceCrm.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PipelineReviewFixes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_deals_contract_id",
                table: "deals");

            migrationBuilder.AddColumn<int>(
                name: "hires",
                table: "headcount_requests",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "headcount_requests",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateOnly>(
                name: "renews_end_date",
                table: "deals",
                type: "date",
                nullable: true);

            // Renewal deals opened before this change renew the end date they were expected to close on.
            migrationBuilder.Sql("UPDATE deals SET renews_end_date = expected_close_date WHERE kind = 'Renewal';");

            migrationBuilder.CreateIndex(
                name: "ix_deals_contract_id_renews_end_date",
                table: "deals",
                columns: new[] { "contract_id", "renews_end_date" },
                unique: true,
                filter: "kind = 'Renewal'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_deals_contract_id_renews_end_date",
                table: "deals");

            migrationBuilder.DropColumn(
                name: "hires",
                table: "headcount_requests");

            migrationBuilder.DropColumn(
                name: "version",
                table: "headcount_requests");

            migrationBuilder.DropColumn(
                name: "renews_end_date",
                table: "deals");

            migrationBuilder.CreateIndex(
                name: "ix_deals_contract_id",
                table: "deals",
                column: "contract_id");
        }
    }
}
