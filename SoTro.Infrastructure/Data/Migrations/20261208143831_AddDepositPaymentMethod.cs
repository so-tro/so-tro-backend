using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoTro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDepositPaymentMethod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "method",
                table: "payments",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                comment: "Hình thức trả. Giá trị: Cash = Tiền mặt; BankTransfer = Chuyển khoản; Deposit = Trừ vào tiền cọc khi trả phòng.",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldComment: "Hình thức trả. Giá trị: Cash = Tiền mặt; BankTransfer = Chuyển khoản.");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "method",
                table: "payments",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                comment: "Hình thức trả. Giá trị: Cash = Tiền mặt; BankTransfer = Chuyển khoản.",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldComment: "Hình thức trả. Giá trị: Cash = Tiền mặt; BankTransfer = Chuyển khoản; Deposit = Trừ vào tiền cọc khi trả phòng.");
        }
    }
}
