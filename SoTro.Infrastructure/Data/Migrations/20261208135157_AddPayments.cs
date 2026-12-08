using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoTro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "carried_to_invoice_id",
                table: "invoices",
                type: "uuid",
                nullable: true,
                comment: "Hóa đơn đã nhận số còn lại của hóa đơn này. Khác null thì không thu ở đây nữa.");

            migrationBuilder.AddColumn<Guid>(
                name: "lease_id",
                table: "invoices",
                type: "uuid",
                nullable: true,
                comment: "Đợt thuê chịu hóa đơn này. Nợ đi theo đợt thuê, không theo phòng.");

            migrationBuilder.AlterColumn<string>(
                name: "kind",
                table: "invoice_lines",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                comment: "Loại dòng. Giá trị: Rent = Tiền phòng; Electricity = Tiền điện và VAT điện; Water = Tiền nước; Service = Phí dịch vụ; Adjustment = Khoản thêm tay, âm là giảm trừ; CarryOver = Nợ hoặc tiền trả dư chuyển từ kỳ trước.",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldComment: "Loại dòng. Giá trị: Rent = Tiền phòng; Electricity = Tiền điện và VAT điện; Water = Tiền nước; Service = Phí dịch vụ; Adjustment = Khoản thêm tay, âm là giảm trừ.");

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ sở hữu."),
                    invoice_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Hóa đơn được trả."),
                    amount = table.Column<long>(type: "bigint", nullable: false, comment: "Số tiền đã nhận (đồng), luôn dương."),
                    method = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Hình thức trả. Giá trị: Cash = Tiền mặt; BankTransfer = Chuyển khoản."),
                    paid_on = table.Column<DateOnly>(type: "date", nullable: false, comment: "Ngày khách trả."),
                    note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, comment: "Ghi chú."),
                    voided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "Lúc hủy. Khác null thì không tính vào số đã thu."),
                    void_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, comment: "Lý do hủy."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payments", x => x.id);
                    table.ForeignKey(
                        name: "fk_payments_invoices_invoice_id",
                        column: x => x.invoice_id,
                        principalTable: "invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payments_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Một lần thu tiền của hóa đơn. Không sửa, không xóa; ghi sai thì hủy và ghi lại.");

            // Hóa đơn lập trước đó: gán đợt thuê mới nhất của phòng trong kỳ, để nợ của chúng chuyển được.
            migrationBuilder.Sql("""
                update invoices i set lease_id = (
                    select l.id from leases l
                    where l.room_id = i.room_id
                      and l.start_date < i.period + interval '1 month'
                      and (l.end_date is null or l.end_date >= i.period)
                    order by l.start_date desc
                    limit 1)
                """);

            migrationBuilder.CreateIndex(
                name: "ix_invoices_carried_to_invoice_id",
                table: "invoices",
                column: "carried_to_invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoices_lease_id",
                table: "invoices",
                column: "lease_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_invoice_id",
                table: "payments",
                column: "invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_owner_id",
                table: "payments",
                column: "owner_id");

            migrationBuilder.AddForeignKey(
                name: "fk_invoices_invoices_carried_to_invoice_id",
                table: "invoices",
                column: "carried_to_invoice_id",
                principalTable: "invoices",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_invoices_leases_lease_id",
                table: "invoices",
                column: "lease_id",
                principalTable: "leases",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_invoices_invoices_carried_to_invoice_id",
                table: "invoices");

            migrationBuilder.DropForeignKey(
                name: "fk_invoices_leases_lease_id",
                table: "invoices");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropIndex(
                name: "ix_invoices_carried_to_invoice_id",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "ix_invoices_lease_id",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "carried_to_invoice_id",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "lease_id",
                table: "invoices");

            migrationBuilder.AlterColumn<string>(
                name: "kind",
                table: "invoice_lines",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                comment: "Loại dòng. Giá trị: Rent = Tiền phòng; Electricity = Tiền điện và VAT điện; Water = Tiền nước; Service = Phí dịch vụ; Adjustment = Khoản thêm tay, âm là giảm trừ.",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldComment: "Loại dòng. Giá trị: Rent = Tiền phòng; Electricity = Tiền điện và VAT điện; Water = Tiền nước; Service = Phí dịch vụ; Adjustment = Khoản thêm tay, âm là giảm trừ; CarryOver = Nợ hoặc tiền trả dư chuyển từ kỳ trước.");
        }
    }
}
