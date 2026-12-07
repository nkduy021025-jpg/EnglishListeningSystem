using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishListeningSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddNgayChoDuyetTaiKhoan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "NgayChoDuyet",
                table: "TaiKhoan",
                type: "datetime(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NgayChoDuyet",
                table: "TaiKhoan");
        }
    }
}
