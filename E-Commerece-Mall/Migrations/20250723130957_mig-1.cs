using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace E_Commerece_Mall.Migrations
{
    /// <inheritdoc />
    public partial class mig1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UserID",
                table: "Vendors",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Vendors_UserID",
                table: "Vendors",
                column: "UserID");

            migrationBuilder.AddForeignKey(
                name: "FK_Vendors_AspNetUsers_UserID",
                table: "Vendors",
                column: "UserID",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Vendors_AspNetUsers_UserID",
                table: "Vendors");

            migrationBuilder.DropIndex(
                name: "IX_Vendors_UserID",
                table: "Vendors");

            migrationBuilder.DropColumn(
                name: "UserID",
                table: "Vendors");
        }
    }
}
