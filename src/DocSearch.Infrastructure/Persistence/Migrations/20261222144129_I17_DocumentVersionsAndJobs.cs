using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocSearch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class I17_DocumentVersionsAndJobs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "content_hash",
                schema: "docs",
                table: "paragraphs",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "markdown",
                schema: "docs",
                table: "documents",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "origin",
                schema: "docs",
                table: "documents",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "corpus");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "retired_at",
                schema: "docs",
                table: "documents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "editions",
                schema: "docs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    edition = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    book = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    language = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    served_document_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_editions", x => x.id);
                    table.UniqueConstraint("ak_editions_edition", x => x.edition);
                    table.ForeignKey(
                        name: "fk_editions_documents_served_document_id",
                        column: x => x.served_document_id,
                        principalSchema: "docs",
                        principalTable: "documents",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "jobs",
                schema: "docs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    target = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    state = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    trigger = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    parameters = table.Column<string>(type: "jsonb", nullable: false),
                    progress = table.Column<string>(type: "jsonb", nullable: true),
                    result = table.Column<string>(type: "jsonb", nullable: true),
                    error = table.Column<string>(type: "text", nullable: true),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    worker_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    lease_id = table.Column<Guid>(type: "uuid", nullable: true),
                    queued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    heartbeat_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    finished_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_jobs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_chunk_embeddings_model_dimensions_content_hash",
                schema: "docs",
                table: "chunk_embeddings",
                columns: new[] { "model", "dimensions", "content_hash" });

            migrationBuilder.CreateIndex(
                name: "ix_editions_served_document_id",
                schema: "docs",
                table: "editions",
                column: "served_document_id");

            migrationBuilder.CreateIndex(
                name: "ix_jobs_active_target",
                schema: "docs",
                table: "jobs",
                column: "target",
                unique: true,
                filter: "state IN ('queued', 'running')");

            migrationBuilder.CreateIndex(
                name: "ix_jobs_state_queued_at",
                schema: "docs",
                table: "jobs",
                columns: new[] { "state", "queued_at" });

            // Data of the rows written before I17 (spec 11 §2): every version so far came from the books folder; one
            // document (editions row) per edition, serving its latest version; the paragraph hashes as the code computes
            // them (SHA-256 of the UTF-8 text, lower-case hex). gen_random_uuid() is a v4 id: only these migrated rows.
            migrationBuilder.Sql("""
                UPDATE docs.paragraphs SET content_hash = encode(sha256(convert_to(text, 'UTF8')), 'hex');

                INSERT INTO docs.editions (id, edition, book, language, served_document_id, created_at, updated_at)
                SELECT DISTINCT ON (edition) gen_random_uuid(), edition, book, language, id, imported_at, imported_at
                FROM docs.documents
                ORDER BY edition, version DESC;

                UPDATE docs.documents d SET retired_at = d.imported_at
                WHERE NOT EXISTS (SELECT 1 FROM docs.editions e WHERE e.served_document_id = d.id);
                """);

            migrationBuilder.AddForeignKey(
                name: "fk_documents_editions_edition",
                schema: "docs",
                table: "documents",
                column: "edition",
                principalSchema: "docs",
                principalTable: "editions",
                principalColumn: "edition",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_documents_editions_edition",
                schema: "docs",
                table: "documents");

            migrationBuilder.DropTable(
                name: "editions",
                schema: "docs");

            migrationBuilder.DropTable(
                name: "jobs",
                schema: "docs");

            migrationBuilder.DropIndex(
                name: "ix_chunk_embeddings_model_dimensions_content_hash",
                schema: "docs",
                table: "chunk_embeddings");

            migrationBuilder.DropColumn(
                name: "content_hash",
                schema: "docs",
                table: "paragraphs");

            migrationBuilder.DropColumn(
                name: "markdown",
                schema: "docs",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "origin",
                schema: "docs",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "retired_at",
                schema: "docs",
                table: "documents");
        }
    }
}
