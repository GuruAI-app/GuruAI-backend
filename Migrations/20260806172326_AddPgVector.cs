using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace GuruAI.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPgVector : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.AddColumn<Vector>(
                name: "Embedding",
                table: "Contents",
                type: "vector(768)",
                nullable: true);

            migrationBuilder.Sql(
                "CREATE INDEX \"IX_Contents_Embedding\" ON \"Contents\" USING hnsw (\"Embedding\" vector_cosine_ops) WHERE \"Embedding\" IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_Contents_Embedding\";");

            migrationBuilder.DropColumn(
                name: "Embedding",
                table: "Contents");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");
        }
    }
}
