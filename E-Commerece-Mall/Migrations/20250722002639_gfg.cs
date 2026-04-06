using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace E_Commerece_Mall.Migrations
{
    /// <inheritdoc />
    public partial class gfg : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StripeAccountId",
                table: "Vendors",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrimaryColor",
                table: "Stores",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SecondaryColor",
                table: "Stores",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VendorID",
                table: "Stores",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Stores_VendorID",
                table: "Stores",
                column: "VendorID");

            migrationBuilder.AddForeignKey(
                name: "FK_Stores_Vendors_VendorID",
                table: "Stores",
                column: "VendorID",
                principalTable: "Vendors",
                principalColumn: "VendorID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Stores_Vendors_VendorID",
                table: "Stores");

            migrationBuilder.DropIndex(
                name: "IX_Stores_VendorID",
                table: "Stores");

            migrationBuilder.DropColumn(
                name: "StripeAccountId",
                table: "Vendors");

            migrationBuilder.DropColumn(
                name: "PrimaryColor",
                table: "Stores");

            migrationBuilder.DropColumn(
                name: "SecondaryColor",
                table: "Stores");

            migrationBuilder.DropColumn(
                name: "VendorID",
                table: "Stores");
        }
    }
}
