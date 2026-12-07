using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoTro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProperties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "properties",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Khóa chính."),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Chủ trọ sở hữu."),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Tên do chủ trọ tự đặt, không trùng trong cùng một chủ trọ."),
                    province = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Tỉnh hoặc thành phố."),
                    ward = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Phường hoặc xã."),
                    address_line = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, comment: "Số nhà, ngõ, đường."),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm tạo (UTC)."),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "Thời điểm cập nhật gần nhất (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_properties", x => x.id);
                    table.ForeignKey(
                        name: "fk_properties_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Nhà trọ. Một chủ trọ có nhiều nhà trọ.");

            migrationBuilder.CreateIndex(
                name: "ix_properties_owner_id_name",
                table: "properties",
                columns: new[] { "owner_id", "name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "properties");
        }
    }
}
