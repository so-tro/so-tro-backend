using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoTro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRoomsAndLeases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "rooms",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ sở hữu."),
                    property_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Nhà trọ chứa phòng."),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "Số hoặc tên phòng, không trùng trong cùng một nhà."),
                    floor = table.Column<int>(type: "integer", nullable: false, comment: "Tầng."),
                    base_rent = table.Column<long>(type: "bigint", nullable: false, comment: "Giá thuê niêm yết mỗi tháng (đồng)."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rooms", x => x.id);
                    table.ForeignKey(
                        name: "fk_rooms_properties_property_id",
                        column: x => x.property_id,
                        principalTable: "properties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rooms_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Phòng trong nhà trọ. Phòng trống hay đang thuê suy ra từ đợt thuê, không lưu.");

            migrationBuilder.CreateTable(
                name: "tenants",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ quản lý."),
                    full_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Họ và tên."),
                    phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true, comment: "Số điện thoại, cũng là số Zalo."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tenants", x => x.id);
                    table.ForeignKey(
                        name: "fk_tenants_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Người thuê đại diện. Không có tài khoản đăng nhập.");

            migrationBuilder.CreateTable(
                name: "leases",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ quản lý."),
                    room_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Phòng được thuê."),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Người thuê đại diện."),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false, comment: "Ngày vào."),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true, comment: "Ngày trả phòng. Null là đang thuê."),
                    rent_amount = table.Column<long>(type: "bigint", nullable: false, comment: "Giá thuê thực tế mỗi tháng (đồng)."),
                    deposit_amount = table.Column<long>(type: "bigint", nullable: false, comment: "Tiền cọc đã nhận (đồng)."),
                    occupants = table.Column<int>(type: "integer", nullable: false, comment: "Số người ở."),
                    deposit_refund = table.Column<long>(type: "bigint", nullable: true, comment: "Tiền cọc đã trả lại khi trả phòng (đồng)."),
                    checkout_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, comment: "Ghi chú khi trả phòng, ví dụ lý do trừ cọc."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_leases", x => x.id);
                    table.CheckConstraint("ck_leases_end_after_start", "end_date IS NULL OR end_date >= start_date");
                    table.ForeignKey(
                        name: "fk_leases_rooms_room_id",
                        column: x => x.room_id,
                        principalTable: "rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_leases_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_leases_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Một đợt thuê phòng. Chưa có ngày trả là đang thuê.");

            migrationBuilder.CreateIndex(
                name: "ix_leases_owner_id",
                table: "leases",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "ix_leases_room_id_start_date",
                table: "leases",
                columns: new[] { "room_id", "start_date" });

            migrationBuilder.CreateIndex(
                name: "ix_leases_tenant_id",
                table: "leases",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_leases_one_active_per_room",
                table: "leases",
                column: "room_id",
                unique: true,
                filter: "end_date IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_rooms_owner_id",
                table: "rooms",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "ix_rooms_property_id_code",
                table: "rooms",
                columns: new[] { "property_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tenants_owner_id",
                table: "tenants",
                column: "owner_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "leases");

            migrationBuilder.DropTable(
                name: "rooms");

            migrationBuilder.DropTable(
                name: "tenants");
        }
    }
}
