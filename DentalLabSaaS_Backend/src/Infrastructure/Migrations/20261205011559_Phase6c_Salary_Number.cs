using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase6c_Salary_Number : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SalaryNumber",
                table: "SalaryPayments",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            // Backfill existing rows with SAL-YYYY-MM-#### per lab/year/month so the
            // unique index below can be created on databases that already have data.
            migrationBuilder.Sql(
                @"UPDATE sp
                  SET sp.SalaryNumber =
                      'SAL-' + CAST(sp.PeriodYear AS varchar(4)) + '-' +
                      RIGHT('00' + CAST(sp.PeriodMonth AS varchar(2)), 2) + '-' +
                      RIGHT('0000' + CAST(x.RowNum AS varchar(4)), 4)
                  FROM SalaryPayments sp
                  INNER JOIN (
                      SELECT SalaryPaymentID,
                             ROW_NUMBER() OVER (
                                 PARTITION BY LabID, PeriodYear, PeriodMonth
                                 ORDER BY SalaryPaymentID) AS RowNum
                      FROM SalaryPayments
                  ) x ON x.SalaryPaymentID = sp.SalaryPaymentID;");

            // Keep the per-month counters in sync with the backfilled numbers so newly
            // generated salaries continue from the last used number.
            migrationBuilder.Sql(
                @"MERGE DocumentSequences AS target
                  USING (
                      SELECT LabID,
                             'Salary-' + RIGHT('00' + CAST(PeriodMonth AS varchar(2)), 2) AS DocumentType,
                             PeriodYear AS [Year],
                             COUNT(*) AS Cnt
                      FROM SalaryPayments
                      GROUP BY LabID, PeriodYear, PeriodMonth
                  ) AS src
                  ON target.LabID = src.LabID
                     AND target.DocumentType = src.DocumentType
                     AND target.[Year] = src.[Year]
                  WHEN MATCHED AND target.LastNumber < src.Cnt THEN
                      UPDATE SET LastNumber = src.Cnt
                  WHEN NOT MATCHED THEN
                      INSERT (LabID, DocumentType, [Year], LastNumber)
                      VALUES (src.LabID, src.DocumentType, src.[Year], src.Cnt);");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryPayments_LabID_SalaryNumber",
                table: "SalaryPayments",
                columns: new[] { "LabID", "SalaryNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SalaryPayments_LabID_SalaryNumber",
                table: "SalaryPayments");

            migrationBuilder.DropColumn(
                name: "SalaryNumber",
                table: "SalaryPayments");
        }
    }
}
