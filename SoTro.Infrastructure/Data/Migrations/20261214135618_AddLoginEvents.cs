using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoTro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLoginEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "login_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Tài khoản được đăng nhập."),
                    result = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Kết quả. Giá trị: Success = Thành công; WrongPassword = Sai mật khẩu; TemporarilyLocked = Đang bị khóa tạm do sai nhiều lần; AccountLocked = Tài khoản bị khóa; EmailNotVerified = Chưa xác thực email."),
                    method = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Cách đăng nhập. Giá trị: Password = Mật khẩu; Google = Google."),
                    ip = table.Column<IPAddress>(type: "inet", nullable: true, comment: "Địa chỉ IP."),
                    user_agent = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, comment: "Chuỗi nhận diện trình duyệt và thiết bị."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_login_events", x => x.id);
                    table.ForeignKey(
                        name: "fk_login_events_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Một lần đăng nhập vào tài khoản có thật, thành công hoặc không. Chỉ thêm, không sửa.");

            migrationBuilder.CreateIndex(
                name: "ix_login_events_user_id_created_at",
                table: "login_events",
                columns: new[] { "user_id", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "login_events");
        }
    }
}
