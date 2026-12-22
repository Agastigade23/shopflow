using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "products",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ImageUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    InStock = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_products", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "products",
                columns: new[] { "Id", "Category", "Currency", "Description", "ImageUrl", "InStock", "Name", "Price" },
                values: new object[,]
                {
                    { "canvas-crossbody", "Travel", "USD", "A hands-free everyday companion in sturdy cotton canvas.", null, 11, "Canvas Crossbody", 72m },
                    { "desk-lamp", "Home", "USD", "A warm pool of light for late-night ideas, with a sculptural ceramic base.", null, 5, "Arc Desk Lamp", 132m },
                    { "everyday-watch", "Accessories", "USD", "A quiet, considered timepiece with a brushed steel case and soft leather strap.", null, 9, "Everyday Watch", 186m },
                    { "linen-throw", "Home", "USD", "Relaxed European linen that gets softer with every slow Sunday.", null, 15, "Washed Linen Throw", 92m },
                    { "pour-over-set", "Home", "USD", "A slow-morning essential, shaped by hand and finished in a soft stone glaze.", null, 12, "Ceramic Pour-over Set", 64m },
                    { "studio-headphones", "Tech", "USD", "Warm, balanced sound with all-day comfort and a beautifully simple silhouette.", null, 18, "Studio Headphones", 148m },
                    { "trail-bottle", "Outdoors", "USD", "Lightweight, leakproof, and ready to go wherever the day takes you.", null, 22, "Trail Bottle", 38m },
                    { "weekender-duffel", "Travel", "USD", "Room for one more adventure, in durable canvas with thoughtful pockets.", null, 7, "Weekender Duffel", 118m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_products_Category",
                table: "products",
                column: "Category");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "products");
        }
    }
}
