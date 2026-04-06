using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace E_Commerece_Mall.Migrations
{
    /// <inheritdoc />
    public partial class StoreKeyword : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {


            migrationBuilder.CreateTable(
                name: "StoreKeywords",
                columns: table => new
                {
                    StoreKeywordId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Keyword = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StoreID = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoreKeywords", x => x.StoreKeywordId);
                    table.ForeignKey(
                        name: "FK_StoreKeywords_Stores_StoreID",
                        column: x => x.StoreID,
                        principalTable: "Stores",
                        principalColumn: "StoreID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StoreKeywords_StoreID",
                table: "StoreKeywords",
                column: "StoreID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StoreKeywords");

            migrationBuilder.AddColumn<string>(
                name: "Keywords",
                table: "Stores",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
