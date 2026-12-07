using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishListeningSystem.Migrations
{
    /// <inheritdoc />
    public partial class UseChoDuyetForInstructorAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ChoDuyet",
                table: "TaiKhoan",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            // Chuyển các yêu cầu đang chờ sang cờ mới trước khi bỏ ngày gửi.
            migrationBuilder.Sql("UPDATE `TaiKhoan` SET `ChoDuyet` = TRUE WHERE `NgayChoDuyet` IS NOT NULL;");

            migrationBuilder.DropColumn(
                name: "NgayChoDuyet",
                table: "TaiKhoan");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "NgayChoDuyet",
                table: "TaiKhoan",
                type: "datetime(6)",
                nullable: true);

            // Dùng thời điểm khôi phục để phiên bản cũ vẫn nhận ra yêu cầu đang chờ.
            migrationBuilder.Sql("UPDATE `TaiKhoan` SET `NgayChoDuyet` = CURRENT_TIMESTAMP(6) WHERE `ChoDuyet` = TRUE;");

            migrationBuilder.DropColumn(
                name: "ChoDuyet",
                table: "TaiKhoan");
        }
    }
}
