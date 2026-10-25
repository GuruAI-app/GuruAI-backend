using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace GuruAI.API.Migrations
{
    /// <inheritdoc />
    public partial class FixVectorColumnType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Contents_Embedding",
                table: "Contents");

            migrationBuilder.AlterColumn<Vector>(
                name: "Embedding",
                table: "Contents",
                type: "vector(768)",
                nullable: true,
                oldClrType: typeof(Vector),
                oldType: "vector",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Vector>(
                name: "Embedding",
                table: "Contents",
                type: "vector",
                nullable: true,
                oldClrType: typeof(Vector),
                oldType: "vector(768)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Contents_Embedding",
                table: "Contents",
                column: "Embedding")
                .Annotation("Npgsql:IndexMethod", "hnsw")
                .Annotation("Npgsql:IndexOperators", new[] { "vector_cosine_ops" });
        }
    }
}
