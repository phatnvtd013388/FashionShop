using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FashionShop.Migrations
{
    /// <inheritdoc />
    public partial class CombineSizes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LetterSizes",
                table: "Products");

            migrationBuilder.RenameColumn(
                name: "NumberSizes",
                table: "Products",
                newName: "Sizes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Sizes",
                table: "Products",
                newName: "NumberSizes");

            migrationBuilder.AddColumn<string>(
                name: "LetterSizes",
                table: "Products",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
