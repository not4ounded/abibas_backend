using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace abibas_back.Migrations
{
    /// <inheritdoc />
    public partial class ChangedColorsItemInProductItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Colors",
                table: "ProductItems");

            migrationBuilder.AddColumn<int>(
                name: "ProductColor",
                table: "ProductItems",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProductColor",
                table: "ProductItems");

            migrationBuilder.AddColumn<string>(
                name: "Colors",
                table: "ProductItems",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }
    }
}
