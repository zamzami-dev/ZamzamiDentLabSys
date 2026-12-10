using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTechnicianDailyCapacity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DailyCapacity",
                table: "Technicians",
                type: "int",
                nullable: false,
                defaultValue: 8);

            // Existing technicians inherit the default capacity of 8 open steps.
            migrationBuilder.Sql("UPDATE Technicians SET DailyCapacity = 8 WHERE DailyCapacity = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DailyCapacity",
                table: "Technicians");
        }
    }
}
