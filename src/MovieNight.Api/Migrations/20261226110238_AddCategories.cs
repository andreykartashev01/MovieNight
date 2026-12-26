using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MovieNight.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Category",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Slug = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TitleEn = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Category", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CategoryMediaItem",
                columns: table => new
                {
                    CategoriesId = table.Column<int>(type: "int", nullable: false),
                    MediaItemsId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoryMediaItem", x => new { x.CategoriesId, x.MediaItemsId });
                    table.ForeignKey(
                        name: "FK_CategoryMediaItem_Category_CategoriesId",
                        column: x => x.CategoriesId,
                        principalTable: "Category",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CategoryMediaItem_MediaItems_MediaItemsId",
                        column: x => x.MediaItemsId,
                        principalTable: "MediaItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Category",
                columns: new[] { "Id", "Slug", "Title", "TitleEn" },
                values: new object[,]
                {
                    { 1, "rock", "Рок", "Rock" },
                    { 2, "pop", "Поп", "Pop" },
                    { 3, "classical", "Классика", "Classical" },
                    { 4, "electronic", "Электро", "Electronic" },
                    { 5, "jazz", "Джаз", "Jazz" },
                    { 6, "hiphop", "Хип-хоп", "Hip-hop" },
                    { 7, "soundtrack", "Саундтрек", "Soundtrack" },
                    { 8, "action", "Боевик", "Action" },
                    { 9, "comedy", "Комедия", "Comedy" },
                    { 10, "drama", "Драма", "Drama" },
                    { 11, "thriller", "Триллер", "Thriller" },
                    { 12, "scifi", "Фантастика", "Sci-fi" },
                    { 13, "documentary", "Документальное", "Documentary" },
                    { 14, "animation", "Анимация", "Animation" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Category_Slug",
                table: "Category",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CategoryMediaItem_MediaItemsId",
                table: "CategoryMediaItem",
                column: "MediaItemsId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CategoryMediaItem");

            migrationBuilder.DropTable(
                name: "Category");
        }
    }
}
