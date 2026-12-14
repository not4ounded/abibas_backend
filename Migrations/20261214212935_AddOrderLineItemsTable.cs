using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace abibas_back.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderLineItemsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CartItems_CheckoutItems_CheckoutItemId",
                table: "CartItems");

            migrationBuilder.DropForeignKey(
                name: "FK_CartItems_OrderItems_OrderItemId",
                table: "CartItems");

            migrationBuilder.DropIndex(
                name: "IX_CartItems_CheckoutItemId",
                table: "CartItems");

            migrationBuilder.DropIndex(
                name: "IX_CartItems_OrderItemId",
                table: "CartItems");

            migrationBuilder.DropColumn(
                name: "CheckoutItemId",
                table: "CartItems");

            migrationBuilder.DropColumn(
                name: "OrderItemId",
                table: "CartItems");

            migrationBuilder.AddColumn<int>(
                name: "StockQuantity",
                table: "ProductItems",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "OrderLineItem",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OrderItemId = table.Column<long>(type: "INTEGER", nullable: false),
                    ProductItemId = table.Column<long>(type: "INTEGER", nullable: false),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    Price = table.Column<decimal>(type: "TEXT", nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    SelectedSize = table.Column<int>(type: "INTEGER", nullable: false),
                    SelectedColor = table.Column<int>(type: "INTEGER", nullable: false),
                    ImageUrl = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderLineItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderLineItem_OrderItems_OrderItemId",
                        column: x => x.OrderItemId,
                        principalTable: "OrderItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderLineItem_ProductItems_ProductItemId",
                        column: x => x.ProductItemId,
                        principalTable: "ProductItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrderLineItem_OrderItemId",
                table: "OrderLineItem",
                column: "OrderItemId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderLineItem_ProductItemId",
                table: "OrderLineItem",
                column: "ProductItemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderLineItem");

            migrationBuilder.DropColumn(
                name: "StockQuantity",
                table: "ProductItems");

            migrationBuilder.AddColumn<long>(
                name: "CheckoutItemId",
                table: "CartItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "OrderItemId",
                table: "CartItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CartItems_CheckoutItemId",
                table: "CartItems",
                column: "CheckoutItemId");

            migrationBuilder.CreateIndex(
                name: "IX_CartItems_OrderItemId",
                table: "CartItems",
                column: "OrderItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_CartItems_CheckoutItems_CheckoutItemId",
                table: "CartItems",
                column: "CheckoutItemId",
                principalTable: "CheckoutItems",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CartItems_OrderItems_OrderItemId",
                table: "CartItems",
                column: "OrderItemId",
                principalTable: "OrderItems",
                principalColumn: "Id");
        }
    }
}
