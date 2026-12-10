using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCaseStepSortOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "CaseSteps",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Existing steps take their stage's order so production timelines stay
            // in the same sequence after the column is introduced.
            migrationBuilder.Sql(@"
UPDATE cs
SET cs.SortOrder = wst.SortOrder
FROM CaseSteps cs
INNER JOIN WorkStageTypes wst ON wst.StageTypeID = cs.StageTypeID;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "CaseSteps");
        }
    }
}
