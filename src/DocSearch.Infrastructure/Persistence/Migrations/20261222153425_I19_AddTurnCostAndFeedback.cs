using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocSearch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class I19_AddTurnCostAndFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "cache_hits",
                schema: "docs",
                table: "turns",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "client_id",
                schema: "docs",
                table: "turns",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "anonymous");

            migrationBuilder.AddColumn<decimal>(
                name: "paid_usd",
                schema: "docs",
                table: "turns",
                type: "numeric(14,8)",
                precision: 14,
                scale: 8,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "provider_calls",
                schema: "docs",
                table: "turns",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "trace_id",
                schema: "docs",
                table: "turns",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "feedback",
                schema: "docs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    turn_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rating = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    client_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_feedback", x => x.id);
                    table.ForeignKey(
                        name: "fk_feedback_turns_turn_id",
                        column: x => x.turn_id,
                        principalSchema: "docs",
                        principalTable: "turns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_turns_client_id_created_at",
                schema: "docs",
                table: "turns",
                columns: new[] { "client_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_turns_created_at",
                schema: "docs",
                table: "turns",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_turns_trace_id",
                schema: "docs",
                table: "turns",
                column: "trace_id");

            migrationBuilder.CreateIndex(
                name: "ix_feedback_turn_id",
                schema: "docs",
                table: "feedback",
                column: "turn_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_feedback_updated_at",
                schema: "docs",
                table: "feedback",
                column: "updated_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "feedback",
                schema: "docs");

            migrationBuilder.DropIndex(
                name: "ix_turns_client_id_created_at",
                schema: "docs",
                table: "turns");

            migrationBuilder.DropIndex(
                name: "ix_turns_created_at",
                schema: "docs",
                table: "turns");

            migrationBuilder.DropIndex(
                name: "ix_turns_trace_id",
                schema: "docs",
                table: "turns");

            migrationBuilder.DropColumn(
                name: "cache_hits",
                schema: "docs",
                table: "turns");

            migrationBuilder.DropColumn(
                name: "client_id",
                schema: "docs",
                table: "turns");

            migrationBuilder.DropColumn(
                name: "paid_usd",
                schema: "docs",
                table: "turns");

            migrationBuilder.DropColumn(
                name: "provider_calls",
                schema: "docs",
                table: "turns");

            migrationBuilder.DropColumn(
                name: "trace_id",
                schema: "docs",
                table: "turns");
        }
    }
}
