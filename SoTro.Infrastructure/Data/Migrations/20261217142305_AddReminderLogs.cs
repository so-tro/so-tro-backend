using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoTro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReminderLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "reminder_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ sở hữu."),
                    invoice_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Hóa đơn được nhắc."),
                    channel = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Kênh đã dùng. Giá trị: Zalo = Mở Zalo của khách để gửi; Sms = Mở ứng dụng tin nhắn SMS; Copy = Chép nội dung để gửi nơi khác."),
                    message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false, comment: "Nội dung đã gửi hoặc chép."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reminder_logs", x => x.id);
                    table.ForeignKey(
                        name: "fk_reminder_logs_invoices_invoice_id",
                        column: x => x.invoice_id,
                        principalTable: "invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reminder_logs_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Một lần chủ trọ nhắc nợ một hóa đơn. Chỉ thêm, không sửa; thời điểm nhắc là CreatedAt.");

            migrationBuilder.CreateIndex(
                name: "ix_reminder_logs_invoice_id",
                table: "reminder_logs",
                column: "invoice_id");

            migrationBuilder.CreateIndex(
                name: "ix_reminder_logs_owner_id",
                table: "reminder_logs",
                column: "owner_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reminder_logs");
        }
    }
}
