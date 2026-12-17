using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoTro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBankReconciliation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "bank_transaction_id",
                table: "payments",
                type: "uuid",
                nullable: true,
                comment: "Giao dịch ngân hàng sinh ra lần thu này. Null là chủ trọ tự ghi.");

            migrationBuilder.CreateTable(
                name: "bank_feed_integrations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính, nằm trong địa chỉ webhook."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ sở hữu."),
                    provider = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Nhà cung cấp. Giá trị: SePay = SePay (sepay.vn)."),
                    secret_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Bản băm SHA-256 của khóa bí mật. Khóa gốc chỉ hiện một lần khi tạo. Rỗng là đã ngắt kết nối."),
                    last_received_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "Lần cuối nhận được giao dịch."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bank_feed_integrations", x => x.id);
                    table.ForeignKey(
                        name: "fk_bank_feed_integrations_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Kết nối nhận biến động số dư của một chủ trọ. Mỗi chủ trọ có một kết nối.");

            migrationBuilder.CreateTable(
                name: "bank_transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ sở hữu."),
                    integration_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kết nối đã báo giao dịch này."),
                    external_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Mã giao dịch bên nhà cung cấp, dùng chống ghi trùng."),
                    account_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true, comment: "Số tài khoản nhận tiền."),
                    amount = table.Column<long>(type: "bigint", nullable: false, comment: "Số tiền (đồng)."),
                    content = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false, comment: "Nội dung chuyển khoản."),
                    transferred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm giao dịch."),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Kết quả đối soát. Giá trị: Matched = Đã khớp hóa đơn và ghi thu tiền; Pending = Chưa khớp, chờ chủ trọ gán hóa đơn; Ignored = Bỏ qua, không phải tiền thu trọ."),
                    reason = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true, comment: "Lý do chưa khớp hoặc bỏ qua. Null khi đã khớp. Giá trị: NoCode = Nội dung không có mã hóa đơn; Ambiguous = Nội dung có nhiều mã hóa đơn khác nhau; NotPayable = Hóa đơn không thu được: chưa phát hành, đã hủy, đã chuyển nợ hoặc đã trả đủ; Outgoing = Không phải tiền vào tài khoản; Manual = Chủ trọ tự bỏ qua hoặc gỡ khỏi hóa đơn."),
                    invoice_id = table.Column<Guid>(type: "uuid", nullable: true, comment: "Hóa đơn đã khớp. Null khi chưa khớp."),
                    raw_payload = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true, comment: "Dữ liệu gốc nhà cung cấp gửi, để tra lại khi cần."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bank_transactions", x => x.id);
                    table.ForeignKey(
                        name: "fk_bank_transactions_bank_feed_integrations_integration_id",
                        column: x => x.integration_id,
                        principalTable: "bank_feed_integrations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_bank_transactions_invoices_invoice_id",
                        column: x => x.invoice_id,
                        principalTable: "invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_bank_transactions_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Một giao dịch tiền vào hoặc ra do ngân hàng báo về. Chỉ thêm, chỉ đổi kết quả đối soát.");

            migrationBuilder.CreateIndex(
                name: "ix_payments_bank_transaction_id",
                table: "payments",
                column: "bank_transaction_id");

            migrationBuilder.CreateIndex(
                name: "ix_bank_feed_integrations_owner_id",
                table: "bank_feed_integrations",
                column: "owner_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_bank_transactions_integration_id_external_id",
                table: "bank_transactions",
                columns: new[] { "integration_id", "external_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_bank_transactions_invoice_id",
                table: "bank_transactions",
                column: "invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_bank_transactions_owner_id_status_transferred_at",
                table: "bank_transactions",
                columns: new[] { "owner_id", "status", "transferred_at" });

            migrationBuilder.AddForeignKey(
                name: "fk_payments_bank_transactions_bank_transaction_id",
                table: "payments",
                column: "bank_transaction_id",
                principalTable: "bank_transactions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_payments_bank_transactions_bank_transaction_id",
                table: "payments");

            migrationBuilder.DropTable(
                name: "bank_transactions");

            migrationBuilder.DropTable(
                name: "bank_feed_integrations");

            migrationBuilder.DropIndex(
                name: "ix_payments_bank_transaction_id",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "bank_transaction_id",
                table: "payments");
        }
    }
}
