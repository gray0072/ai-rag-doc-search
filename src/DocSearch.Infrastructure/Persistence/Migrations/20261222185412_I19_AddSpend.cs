using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocSearch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class I19_AddSpend : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "spend",
                schema: "docs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    turn_id = table.Column<Guid>(type: "uuid", nullable: false),
                    client_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    paid_usd = table.Column<decimal>(type: "numeric(14,8)", precision: 14, scale: 8, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_spend", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_spend_client_id_created_at",
                schema: "docs",
                table: "spend",
                columns: new[] { "client_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_spend_created_at",
                schema: "docs",
                table: "spend",
                column: "created_at");

            // The spend of the turns stored before this migration (review S18: the budgets summed the turns, so deleting a
            // conversation reset them).
            migrationBuilder.Sql("""
                INSERT INTO docs.spend (id, turn_id, client_id, created_at, paid_usd)
                SELECT gen_random_uuid(), id, client_id, created_at, paid_usd FROM docs.turns WHERE paid_usd > 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "spend",
                schema: "docs");
        }
    }
}
