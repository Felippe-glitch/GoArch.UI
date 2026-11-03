using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GoArchUI.Core.Infra.Migrations
{
    /// <inheritdoc />
    public partial class ComponentSlugPerAuthor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_components_author_id",
                schema: "public",
                table: "components");

            migrationBuilder.DropIndex(
                name: "IX_components_slug",
                schema: "public",
                table: "components");

            migrationBuilder.CreateIndex(
                name: "IX_components_author_id_slug",
                schema: "public",
                table: "components",
                columns: new[] { "author_id", "slug" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_components_author_id_slug",
                schema: "public",
                table: "components");

            migrationBuilder.CreateIndex(
                name: "IX_components_author_id",
                schema: "public",
                table: "components",
                column: "author_id");

            migrationBuilder.CreateIndex(
                name: "IX_components_slug",
                schema: "public",
                table: "components",
                column: "slug",
                unique: true);
        }
    }
}
