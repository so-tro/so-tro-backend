using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoTro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    admin_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Quản trị viên thực hiện."),
                    action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Hành động. Giá trị: LockOwner = Khóa tài khoản; UnlockOwner = Mở khóa tài khoản; ResetPassword = Gửi đặt lại mật khẩu."),
                    target_user_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Tài khoản bị tác động."),
                    detail = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, comment: "Chi tiết, ví dụ lý do khóa."),
                    ip = table.Column<IPAddress>(type: "inet", nullable: true, comment: "Địa chỉ IP của quản trị viên."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_logs", x => x.id);
                    table.ForeignKey(
                        name: "fk_audit_logs_users_admin_id",
                        column: x => x.admin_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_audit_logs_users_target_user_id",
                        column: x => x.target_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Nhật ký thao tác của quản trị viên. Chỉ thêm, không sửa, không xóa.");

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_admin_id",
                table: "audit_logs",
                column: "admin_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_created_at",
                table: "audit_logs",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_target_user_id",
                table: "audit_logs",
                column: "target_user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_logs");
        }
    }
}
