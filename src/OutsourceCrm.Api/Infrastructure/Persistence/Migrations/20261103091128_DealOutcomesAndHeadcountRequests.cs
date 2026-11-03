using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OutsourceCrm.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DealOutcomesAndHeadcountRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "deals",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "headcount_requests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    company_id = table.Column<Guid>(type: "uuid", nullable: false),
                    client_id = table.Column<Guid>(type: "uuid", nullable: false),
                    deal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    role_title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    positions = table.Column<int>(type: "integer", nullable: false),
                    rate_line_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_headcount_requests", x => x.id);
                    table.ForeignKey(
                        name: "fk_headcount_requests_clients_client_id",
                        column: x => x.client_id,
                        principalTable: "clients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_headcount_requests_deals_deal_id",
                        column: x => x.deal_id,
                        principalTable: "deals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_headcount_requests_rate_line_rate_line_id",
                        column: x => x.rate_line_id,
                        principalTable: "rate_line",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_headcount_requests_client_id",
                table: "headcount_requests",
                column: "client_id");

            migrationBuilder.CreateIndex(
                name: "ix_headcount_requests_deal_id",
                table: "headcount_requests",
                column: "deal_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_headcount_requests_rate_line_id",
                table: "headcount_requests",
                column: "rate_line_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "headcount_requests");

            migrationBuilder.DropColumn(
                name: "version",
                table: "deals");
        }
    }
}
