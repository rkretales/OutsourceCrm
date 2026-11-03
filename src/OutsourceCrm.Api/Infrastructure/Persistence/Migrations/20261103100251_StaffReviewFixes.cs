using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OutsourceCrm.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StaffReviewFixes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_headcount_requests_replaces_deployment_id",
                table: "headcount_requests");

            migrationBuilder.CreateIndex(
                name: "ix_headcount_requests_replaces_deployment_id",
                table: "headcount_requests",
                column: "replaces_deployment_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_deployments_staff_member_id_status_end_date",
                table: "deployments",
                columns: new[] { "staff_member_id", "status", "end_date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_headcount_requests_replaces_deployment_id",
                table: "headcount_requests");

            migrationBuilder.DropIndex(
                name: "ix_deployments_staff_member_id_status_end_date",
                table: "deployments");

            migrationBuilder.CreateIndex(
                name: "ix_headcount_requests_replaces_deployment_id",
                table: "headcount_requests",
                column: "replaces_deployment_id");
        }
    }
}
