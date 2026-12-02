using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoTro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true, comment: "Email đăng nhập, lưu dạng chữ thường. Phải có email hoặc số điện thoại."),
                    phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true, comment: "Số điện thoại đăng nhập."),
                    password_hash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, comment: "Bản băm mật khẩu, không lưu mật khẩu gốc. Null nếu chỉ đăng nhập bằng Google."),
                    google_subject = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true, comment: "Mã định danh tài khoản Google (sub). Null nếu chưa liên kết Google."),
                    security_stamp = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Đổi khi đổi mật khẩu hoặc khóa tài khoản, để vô hiệu phiên cũ."),
                    full_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Họ và tên."),
                    role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Vai trò. Giá trị: Owner = Chủ trọ; Admin = Quản trị viên."),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Trạng thái tài khoản. Giá trị: PendingVerification = Chờ xác thực; Active = Đang hoạt động; Locked = Bị khóa."),
                    email_confirmed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "Thời điểm xác thực email. Null là chưa xác thực."),
                    terms_accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "Thời điểm đồng ý điều khoản sử dụng."),
                    access_failed_count = table.Column<int>(type: "integer", nullable: false, comment: "Số lần đăng nhập sai liên tiếp."),
                    lockout_end_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "Khóa tạm đến thời điểm này do đăng nhập sai nhiều lần."),
                    last_login_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "Lần đăng nhập gần nhất."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.CheckConstraint("ck_users_email_lowercase", "email = lower(email)");
                    table.CheckConstraint("ck_users_email_or_phone", "email IS NOT NULL OR phone IS NOT NULL");
                    table.CheckConstraint("ck_users_password_or_google", "password_hash IS NOT NULL OR google_subject IS NOT NULL");
                },
                comment: "Tài khoản chủ trọ hoặc admin. Phải có email hoặc số điện thoại. Người thuê không có tài khoản.");

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Tài khoản được cấp token."),
                    token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false, comment: "Bản băm của token."),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm hết hạn."),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "Thời điểm bị thu hồi. Null là chưa thu hồi."),
                    replaced_by_id = table.Column<Guid>(type: "uuid", nullable: true, comment: "Token mới thay cho token này khi làm mới phiên."),
                    created_ip = table.Column<IPAddress>(type: "inet", nullable: true, comment: "Địa chỉ IP lúc cấp token."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_refresh_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_refresh_tokens_refresh_tokens_replaced_by_id",
                        column: x => x.replaced_by_id,
                        principalTable: "refresh_tokens",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_refresh_tokens_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Refresh token, chỉ lưu bản băm.");

            migrationBuilder.CreateTable(
                name: "user_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Tài khoản được cấp mã."),
                    purpose = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Mục đích: xác thực email hoặc đặt lại mật khẩu. Giá trị: EmailVerification = Xác thực email; PasswordReset = Đặt lại mật khẩu."),
                    token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false, comment: "Bản băm của mã."),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm hết hạn. Đặt lại mật khẩu có hiệu lực 30 phút."),
                    used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "Thời điểm đã dùng. Mã chỉ dùng một lần."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_tokens_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Mã dùng một lần để xác thực email hoặc đặt lại mật khẩu, chỉ lưu bản băm.");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_replaced_by_id",
                table: "refresh_tokens",
                column: "replaced_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_token_hash",
                table: "refresh_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_user_id",
                table: "refresh_tokens",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_tokens_token_hash",
                table: "user_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_tokens_user_id",
                table: "user_tokens",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_users_email",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_users_google_subject",
                table: "users",
                column: "google_subject",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_users_phone",
                table: "users",
                column: "phone",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "refresh_tokens");

            migrationBuilder.DropTable(
                name: "user_tokens");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
