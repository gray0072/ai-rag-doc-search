using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocSearch.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// ADR-0009: an HNSW index for the 3072-dimension vectors of the recommended configuration, used when
    /// <c>Search:VectorIndex</c> is <c>Hnsw</c>. The column is an untyped <c>vector</c> (several models side by side), and
    /// HNSW on <c>vector</c> allows at most 2000 dimensions, so the index is a partial expression index on
    /// <c>halfvec(3072)</c> (16-bit floats, up to 4000 dimensions). The vector query repeats the expression and the
    /// predicate (<c>VectorQuery</c>). EF Core cannot model it: raw SQL, not in the model snapshot.
    /// </summary>
    public partial class I14_AddHnswIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "CREATE INDEX ix_chunk_embeddings_hnsw_3072 ON docs.chunk_embeddings " +
                "USING hnsw ((vector::halfvec(3072)) halfvec_cosine_ops) WITH (m = 16, ef_construction = 64) " +
                "WHERE dimensions = 3072;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS docs.ix_chunk_embeddings_hnsw_3072;");
        }
    }
}
