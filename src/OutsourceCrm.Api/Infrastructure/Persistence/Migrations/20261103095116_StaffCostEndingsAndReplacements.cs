using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OutsourceCrm.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StaffCostEndingsAndReplacements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "monthly_cost",
                table: "staff_members",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "replaces_deployment_id",
                table: "headcount_requests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "end_reason",
                table: "deployments",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_headcount_requests_replaces_deployment_id",
                table: "headcount_requests",
                column: "replaces_deployment_id");

            migrationBuilder.CreateIndex(
                name: "ix_deployments_company_id_status_start_date",
                table: "deployments",
                columns: new[] { "company_id", "status", "start_date" });

            migrationBuilder.AddForeignKey(
                name: "fk_headcount_requests_deployments_replaces_deployment_id",
                table: "headcount_requests",
                column: "replaces_deployment_id",
                principalTable: "deployments",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_headcount_requests_deployments_replaces_deployment_id",
                table: "headcount_requests");

            migrationBuilder.DropIndex(
                name: "ix_headcount_requests_replaces_deployment_id",
                table: "headcount_requests");

            migrationBuilder.DropIndex(
                name: "ix_deployments_company_id_status_start_date",
                table: "deployments");

            migrationBuilder.DropColumn(
                name: "monthly_cost",
                table: "staff_members");

            migrationBuilder.DropColumn(
                name: "replaces_deployment_id",
                table: "headcount_requests");

            migrationBuilder.DropColumn(
                name: "end_reason",
                table: "deployments");
        }
    }
}
