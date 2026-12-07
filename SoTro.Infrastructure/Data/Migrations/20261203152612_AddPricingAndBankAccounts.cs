using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SoTro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPricingAndBankAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "bank_account_id",
                table: "properties",
                type: "uuid",
                nullable: true,
                comment: "Tài khoản nhận tiền của nhà này. Null là chưa chọn.");

            migrationBuilder.CreateTable(
                name: "bank_accounts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ sở hữu."),
                    bank_bin = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false, comment: "Mã BIN của ngân hàng, dùng sinh VietQR."),
                    bank_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Tên ngân hàng."),
                    account_number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Số tài khoản."),
                    account_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Tên chủ tài khoản, viết hoa."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bank_accounts", x => x.id);
                    table.ForeignKey(
                        name: "fk_bank_accounts_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Tài khoản ngân hàng nhận tiền của chủ trọ.");

            migrationBuilder.CreateTable(
                name: "pricing_configs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ sở hữu."),
                    property_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Nhà trọ áp dụng."),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false, comment: "Ngày đầu của kỳ bắt đầu áp dụng."),
                    electricity_mode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Cách tính tiền điện. Giá trị: Flat = Một đơn giá cho mọi kWh; Tiered = Bậc thang theo biểu giá EVN."),
                    electricity_price = table.Column<long>(type: "bigint", nullable: false, comment: "Đơn giá điện mỗi kWh khi tính giá phẳng (đồng)."),
                    vat_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false, comment: "Phần trăm VAT cộng vào tiền điện. 0 là không cộng."),
                    water_mode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Cách tính tiền nước. Giá trị: PerCubicMeter = Theo số m³; PerPerson = Theo số người ở; PerRoom = Cố định theo phòng."),
                    water_price = table.Column<long>(type: "bigint", nullable: false, comment: "Đơn giá nước: mỗi m³, mỗi người hoặc mỗi phòng tùy cách tính (đồng)."),
                    water_minimum = table.Column<int>(type: "integer", nullable: false, comment: "Số m³ tính tối thiểu khi tính theo m³. 0 là không đặt."),
                    invoice_due_day = table.Column<int>(type: "integer", nullable: false, comment: "Ngày hạn thanh toán trong tháng (1 đến 28)."),
                    round_to_thousand = table.Column<bool>(type: "boolean", nullable: false, comment: "Làm tròn tổng hóa đơn đến 1.000đ."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pricing_configs", x => x.id);
                    table.CheckConstraint("ck_pricing_configs_due_day", "invoice_due_day BETWEEN 1 AND 28");
                    table.ForeignKey(
                        name: "fk_pricing_configs_properties_property_id",
                        column: x => x.property_id,
                        principalTable: "properties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pricing_configs_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Cách tính tiền của một nhà trọ, áp dụng từ một kỳ. Đổi giá cho kỳ sau thì thêm bản mới.");

            migrationBuilder.CreateTable(
                name: "service_fees",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ sở hữu."),
                    property_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Nhà trọ áp dụng."),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Tên khoản phí."),
                    fee_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, comment: "Cách tính. Giá trị: PerRoom = Theo phòng; PerPerson = Theo người; PerVehicle = Theo xe."),
                    amount = table.Column<long>(type: "bigint", nullable: false, comment: "Đơn giá mỗi tháng (đồng)."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_service_fees", x => x.id);
                    table.ForeignKey(
                        name: "fk_service_fees_properties_property_id",
                        column: x => x.property_id,
                        principalTable: "properties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_service_fees_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Khoản phí dịch vụ của một nhà trọ, ví dụ wifi, rác, gửi xe.");

            migrationBuilder.CreateTable(
                name: "tariff_schedules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Tên biểu giá."),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false, comment: "Ngày bắt đầu hiệu lực."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tariff_schedules", x => x.id);
                },
                comment: "Biểu giá điện bậc thang dùng chung cho mọi chủ trọ, có ngày hiệu lực.");

            migrationBuilder.CreateTable(
                name: "tariff_tiers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    schedule_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Biểu giá chứa bậc này."),
                    tier_no = table.Column<int>(type: "integer", nullable: false, comment: "Số thứ tự bậc, bắt đầu từ 1."),
                    up_to_kwh = table.Column<int>(type: "integer", nullable: true, comment: "Số kWh cao nhất của bậc. Null là bậc cuối."),
                    unit_price = table.Column<long>(type: "bigint", nullable: false, comment: "Đơn giá mỗi kWh, chưa VAT (đồng).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tariff_tiers", x => x.id);
                    table.ForeignKey(
                        name: "fk_tariff_tiers_tariff_schedules_schedule_id",
                        column: x => x.schedule_id,
                        principalTable: "tariff_schedules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Một bậc trong biểu giá điện.");

            migrationBuilder.InsertData(
                table: "tariff_schedules",
                columns: new[] { "id", "created_at", "effective_from", "name", "updated_at" },
                values: new object[] { new Guid("b1a1c0de-0000-4000-8000-000020261101"), new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new DateOnly(2026, 11, 1), "EVN sinh hoạt 5 bậc", new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });

            migrationBuilder.InsertData(
                table: "tariff_tiers",
                columns: new[] { "id", "schedule_id", "tier_no", "unit_price", "up_to_kwh" },
                values: new object[,]
                {
                    { new Guid("b1a1c0de-0000-4000-8000-000000000001"), new Guid("b1a1c0de-0000-4000-8000-000020261101"), 1, 1901L, 100 },
                    { new Guid("b1a1c0de-0000-4000-8000-000000000002"), new Guid("b1a1c0de-0000-4000-8000-000020261101"), 2, 2289L, 200 },
                    { new Guid("b1a1c0de-0000-4000-8000-000000000003"), new Guid("b1a1c0de-0000-4000-8000-000020261101"), 3, 2894L, 400 },
                    { new Guid("b1a1c0de-0000-4000-8000-000000000004"), new Guid("b1a1c0de-0000-4000-8000-000020261101"), 4, 3456L, 700 },
                    { new Guid("b1a1c0de-0000-4000-8000-000000000005"), new Guid("b1a1c0de-0000-4000-8000-000020261101"), 5, 3844L, null }
                });

            migrationBuilder.CreateIndex(
                name: "ix_properties_bank_account_id",
                table: "properties",
                column: "bank_account_id");

            migrationBuilder.CreateIndex(
                name: "ix_bank_accounts_owner_id_bank_bin_account_number",
                table: "bank_accounts",
                columns: new[] { "owner_id", "bank_bin", "account_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pricing_configs_owner_id",
                table: "pricing_configs",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "ix_pricing_configs_property_id_effective_from",
                table: "pricing_configs",
                columns: new[] { "property_id", "effective_from" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_service_fees_owner_id",
                table: "service_fees",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "ix_service_fees_property_id_name",
                table: "service_fees",
                columns: new[] { "property_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tariff_schedules_effective_from",
                table: "tariff_schedules",
                column: "effective_from",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tariff_tiers_schedule_id_tier_no",
                table: "tariff_tiers",
                columns: new[] { "schedule_id", "tier_no" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_properties_bank_accounts_bank_account_id",
                table: "properties",
                column: "bank_account_id",
                principalTable: "bank_accounts",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_properties_bank_accounts_bank_account_id",
                table: "properties");

            migrationBuilder.DropTable(
                name: "bank_accounts");

            migrationBuilder.DropTable(
                name: "pricing_configs");

            migrationBuilder.DropTable(
                name: "service_fees");

            migrationBuilder.DropTable(
                name: "tariff_tiers");

            migrationBuilder.DropTable(
                name: "tariff_schedules");

            migrationBuilder.DropIndex(
                name: "ix_properties_bank_account_id",
                table: "properties");

            migrationBuilder.DropColumn(
                name: "bank_account_id",
                table: "properties");
        }
    }
}
