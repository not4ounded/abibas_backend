using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace abibas_back.Migrations
{
    /// <inheritdoc />
    public partial class AddDbSetForOrderLineItemsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderLineItem_OrderItems_OrderItemId",
                table: "OrderLineItem");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderLineItem_ProductItems_ProductItemId",
                table: "OrderLineItem");

            migrationBuilder.DropTable(
                name: "CheckoutItems");

            migrationBuilder.DropPrimaryKey(
                name: "PK_OrderLineItem",
                table: "OrderLineItem");

            migrationBuilder.DropColumn(
                name: "PaymentToken",
                table: "PaymentMethods");

            migrationBuilder.RenameTable(
                name: "OrderLineItem",
                newName: "OrderLineItems");

            migrationBuilder.RenameIndex(
                name: "IX_OrderLineItem_ProductItemId",
                table: "OrderLineItems",
                newName: "IX_OrderLineItems_ProductItemId");

            migrationBuilder.RenameIndex(
                name: "IX_OrderLineItem_OrderItemId",
                table: "OrderLineItems",
                newName: "IX_OrderLineItems_OrderItemId");

            migrationBuilder.AddColumn<long>(
                name: "PaymentMethodId",
                table: "OrderItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_OrderLineItems",
                table: "OrderLineItems",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentMethods_UserItemId",
                table: "PaymentMethods",
                column: "UserItemId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_PaymentMethodId",
                table: "OrderItems",
                column: "PaymentMethodId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderItems_PaymentMethods_PaymentMethodId",
                table: "OrderItems",
                column: "PaymentMethodId",
                principalTable: "PaymentMethods",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderLineItems_OrderItems_OrderItemId",
                table: "OrderLineItems",
                column: "OrderItemId",
                principalTable: "OrderItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderLineItems_ProductItems_ProductItemId",
                table: "OrderLineItems",
                column: "ProductItemId",
                principalTable: "ProductItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PaymentMethods_UserItems_UserItemId",
                table: "PaymentMethods",
                column: "UserItemId",
                principalTable: "UserItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderItems_PaymentMethods_PaymentMethodId",
                table: "OrderItems");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderLineItems_OrderItems_OrderItemId",
                table: "OrderLineItems");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderLineItems_ProductItems_ProductItemId",
                table: "OrderLineItems");

            migrationBuilder.DropForeignKey(
                name: "FK_PaymentMethods_UserItems_UserItemId",
                table: "PaymentMethods");

            migrationBuilder.DropIndex(
                name: "IX_PaymentMethods_UserItemId",
                table: "PaymentMethods");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_PaymentMethodId",
                table: "OrderItems");

            migrationBuilder.DropPrimaryKey(
                name: "PK_OrderLineItems",
                table: "OrderLineItems");

            migrationBuilder.DropColumn(
                name: "PaymentMethodId",
                table: "OrderItems");

            migrationBuilder.RenameTable(
                name: "OrderLineItems",
                newName: "OrderLineItem");

            migrationBuilder.RenameIndex(
                name: "IX_OrderLineItems_ProductItemId",
                table: "OrderLineItem",
                newName: "IX_OrderLineItem_ProductItemId");

            migrationBuilder.RenameIndex(
                name: "IX_OrderLineItems_OrderItemId",
                table: "OrderLineItem",
                newName: "IX_OrderLineItem_OrderItemId");

            migrationBuilder.AddColumn<string>(
                name: "PaymentToken",
                table: "PaymentMethods",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "PK_OrderLineItem",
                table: "OrderLineItem",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "CheckoutItems",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ApartmentNumber = table.Column<string>(type: "TEXT", nullable: false),
                    CVV = table.Column<string>(type: "TEXT", nullable: false),
                    CardExpired = table.Column<string>(type: "TEXT", nullable: false),
                    City = table.Column<string>(type: "TEXT", nullable: false),
                    CreditCardNumber = table.Column<string>(type: "TEXT", nullable: false),
                    Delivery = table.Column<int>(type: "INTEGER", nullable: false),
                    PromoCode = table.Column<string>(type: "TEXT", nullable: true),
                    Region = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    Street = table.Column<string>(type: "TEXT", nullable: false),
                    StreetNumber = table.Column<string>(type: "TEXT", nullable: false),
                    TotalPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                    UserItemId = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckoutItems", x => x.Id);
                });

            migrationBuilder.AddForeignKey(
                name: "FK_OrderLineItem_OrderItems_OrderItemId",
                table: "OrderLineItem",
                column: "OrderItemId",
                principalTable: "OrderItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderLineItem_ProductItems_ProductItemId",
                table: "OrderLineItem",
                column: "ProductItemId",
                principalTable: "ProductItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
