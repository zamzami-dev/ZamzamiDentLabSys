using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase7_Expense_Number : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExpenseNumber",
                table: "Expenses",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            // Backfill existing rows with unique per-lab/year numbers before the
            // unique index is created so upgrades of live databases don't fail.
            migrationBuilder.Sql(@"
UPDATE e
SET ExpenseNumber = 'EXP-' + CAST(YEAR(x.ExpenseDate) AS varchar(4)) + '-' +
    RIGHT('0000' + CAST(x.rn AS varchar(10)), 4)
FROM Expenses e
INNER JOIN (
    SELECT ExpenseID, ExpenseDate,
           ROW_NUMBER() OVER (PARTITION BY LabID, YEAR(ExpenseDate) ORDER BY ExpenseID) AS rn
    FROM Expenses
) x ON x.ExpenseID = e.ExpenseID;");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_LabID_ExpenseNumber",
                table: "Expenses",
                columns: new[] { "LabID", "ExpenseNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Expenses_LabID_ExpenseNumber",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "ExpenseNumber",
                table: "Expenses");
        }
    }
}
