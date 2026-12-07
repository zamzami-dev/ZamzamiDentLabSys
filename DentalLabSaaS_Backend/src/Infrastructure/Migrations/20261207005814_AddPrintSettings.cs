using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPrintSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PrintFooterText",
                table: "Labs",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrintHeaderText",
                table: "Labs",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrintOrientation",
                table: "Labs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Portrait");

            migrationBuilder.AddColumn<string>(
                name: "PrintPaperSize",
                table: "Labs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "A4");

            migrationBuilder.AddColumn<bool>(
                name: "PrintShowAddress",
                table: "Labs",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrintShowDate",
                table: "Labs",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrintShowEmail",
                table: "Labs",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrintShowLabName",
                table: "Labs",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrintShowLogo",
                table: "Labs",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrintShowPageNumbers",
                table: "Labs",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrintShowPhone",
                table: "Labs",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "PrintShowUserName",
                table: "Labs",
                type: "bit",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PrintFooterText",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "PrintHeaderText",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "PrintOrientation",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "PrintPaperSize",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "PrintShowAddress",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "PrintShowDate",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "PrintShowEmail",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "PrintShowLabName",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "PrintShowLogo",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "PrintShowPageNumbers",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "PrintShowPhone",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "PrintShowUserName",
                table: "Labs");
        }
    }
}
