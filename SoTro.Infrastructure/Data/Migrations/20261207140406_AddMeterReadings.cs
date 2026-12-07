using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoTro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMeterReadings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "meter_readings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ sở hữu."),
                    room_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Phòng được chốt số."),
                    period = table.Column<DateOnly>(type: "date", nullable: false, comment: "Ngày 1 của tháng tính tiền."),
                    kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Điện hay nước. Giá trị: Electricity = Điện (kWh); Water = Nước (m³)."),
                    previous_value = table.Column<decimal>(type: "numeric(12,1)", precision: 12, scale: 1, nullable: false, comment: "Số đầu kỳ."),
                    current_value = table.Column<decimal>(type: "numeric(12,1)", precision: 12, scale: 1, nullable: false, comment: "Số cuối kỳ."),
                    consumption = table.Column<decimal>(type: "numeric(12,1)", precision: 12, scale: 1, nullable: false, comment: "Số đã dùng trong kỳ."),
                    old_meter_final = table.Column<decimal>(type: "numeric(12,1)", precision: 12, scale: 1, nullable: true, comment: "Số cuối của đồng hồ cũ. Null là không thay đồng hồ."),
                    new_meter_start = table.Column<decimal>(type: "numeric(12,1)", precision: 12, scale: 1, nullable: true, comment: "Số đầu của đồng hồ mới. Null là không thay đồng hồ."),
                    note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, comment: "Ghi chú, ví dụ ngày thay đồng hồ."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_meter_readings", x => x.id);
                    table.ForeignKey(
                        name: "fk_meter_readings_rooms_room_id",
                        column: x => x.room_id,
                        principalTable: "rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_meter_readings_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Chỉ số một đồng hồ của một phòng trong một kỳ.");

            migrationBuilder.CreateIndex(
                name: "ix_meter_readings_owner_id_period",
                table: "meter_readings",
                columns: new[] { "owner_id", "period" });

            migrationBuilder.CreateIndex(
                name: "ix_meter_readings_room_id_period_kind",
                table: "meter_readings",
                columns: new[] { "room_id", "period", "kind" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "meter_readings");
        }
    }
}
