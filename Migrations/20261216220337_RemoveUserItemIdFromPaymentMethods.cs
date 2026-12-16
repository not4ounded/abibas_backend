using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace abibas_back.Migrations
{
    /// <inheritdoc />
    public partial class RemoveUserItemIdFromPaymentMethods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PaymentMethods_UserItems_UserItemId",
                table: "PaymentMethods");

            migrationBuilder.DropIndex(
                name: "IX_PaymentMethods_UserItemId",
                table: "PaymentMethods");

            migrationBuilder.DropColumn(
                name: "UserItemId",
                table: "PaymentMethods");

            migrationBuilder.AlterColumn<string>(
                name: "ApartmentNumber",
                table: "OrderItems",
                type: "TEXT",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "UserItemId",
                table: "PaymentMethods",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AlterColumn<string>(
                name: "ApartmentNumber",
                table: "OrderItems",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentMethods_UserItemId",
                table: "PaymentMethods",
                column: "UserItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_PaymentMethods_UserItems_UserItemId",
                table: "PaymentMethods",
                column: "UserItemId",
                principalTable: "UserItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
