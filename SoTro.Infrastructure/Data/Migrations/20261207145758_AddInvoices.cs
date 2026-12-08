using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoTro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "invoices",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ sở hữu."),
                    property_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Nhà trọ."),
                    room_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Phòng."),
                    period = table.Column<DateOnly>(type: "date", nullable: false, comment: "Ngày 1 của tháng tính tiền."),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Trạng thái. Giá trị: Draft = Nháp, còn sửa được; Issued = Đã phát hành, bị khóa; Void = Đã hủy, giữ làm lịch sử."),
                    room_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "Số phòng lúc lập."),
                    tenant_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Tên khách lúc lập."),
                    round_to_thousand = table.Column<bool>(type: "boolean", nullable: false, comment: "Làm tròn tổng đến 1.000đ."),
                    total = table.Column<long>(type: "bigint", nullable: false, comment: "Tổng phải trả (đồng)."),
                    code = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: true, comment: "Mã hóa đơn, cũng là nội dung chuyển khoản. Không trùng trong toàn hệ thống."),
                    public_token = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true, comment: "Mã ngẫu nhiên trong link khách xem."),
                    issued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "Lúc phát hành."),
                    due_date = table.Column<DateOnly>(type: "date", nullable: true, comment: "Hạn thanh toán."),
                    property_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "Tên nhà lúc phát hành."),
                    bank_bin = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: true, comment: "Mã BIN ngân hàng nhận tiền. Null là nhà chưa chọn tài khoản."),
                    bank_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "Tên ngân hàng."),
                    account_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true, comment: "Số tài khoản."),
                    account_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "Tên chủ tài khoản."),
                    void_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, comment: "Lý do hủy."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_invoices", x => x.id);
                    table.ForeignKey(
                        name: "fk_invoices_properties_property_id",
                        column: x => x.property_id,
                        principalTable: "properties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_invoices_rooms_room_id",
                        column: x => x.room_id,
                        principalTable: "rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_invoices_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Hóa đơn một phòng trong một kỳ. Tên nhà, tên khách, tài khoản và các dòng tiền được chụp lại,\n            để sửa dữ liệu sau này không làm đổi hóa đơn đã phát hành.");

            migrationBuilder.CreateTable(
                name: "invoice_lines",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ sở hữu."),
                    invoice_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Hóa đơn chứa dòng này."),
                    line_no = table.Column<int>(type: "integer", nullable: false, comment: "Thứ tự hiển thị."),
                    kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Loại dòng. Giá trị: Rent = Tiền phòng; Electricity = Tiền điện và VAT điện; Water = Tiền nước; Service = Phí dịch vụ; Adjustment = Khoản thêm tay, âm là giảm trừ."),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Tên khoản."),
                    quantity = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false, comment: "Số lượng."),
                    unit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "Đơn vị."),
                    unit_price = table.Column<long>(type: "bigint", nullable: true, comment: "Đơn giá, null khi không có một đơn giá chung."),
                    amount = table.Column<long>(type: "bigint", nullable: false, comment: "Thành tiền, âm là giảm trừ."),
                    note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, comment: "Ghi chú, ví dụ số cũ và số mới của đồng hồ.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_invoice_lines", x => x.id);
                    table.ForeignKey(
                        name: "fk_invoice_lines_invoices_invoice_id",
                        column: x => x.invoice_id,
                        principalTable: "invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_invoice_lines_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Một dòng tiền đã chụp lại trên hóa đơn.");

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_invoice_id",
                table: "invoice_lines",
                column: "invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_owner_id",
                table: "invoice_lines",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoices_code",
                table: "invoices",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_invoices_owner_id_property_id_period",
                table: "invoices",
                columns: new[] { "owner_id", "property_id", "period" });

            migrationBuilder.CreateIndex(
                name: "ix_invoices_property_id",
                table: "invoices",
                column: "property_id");

            migrationBuilder.CreateIndex(
                name: "ix_invoices_public_token",
                table: "invoices",
                column: "public_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_invoices_room_id_period",
                table: "invoices",
                columns: new[] { "room_id", "period" },
                unique: true,
                filter: "status <> 'Void'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "invoice_lines");

            migrationBuilder.DropTable(
                name: "invoices");
        }
    }
}
