using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase3features : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ExpenseID",
                table: "CashTransactions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Custodies",
                columns: table => new
                {
                    CustodyID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    EmployeeID = table.Column<int>(type: "int", nullable: true),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CashAccountID = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CashTransactionID = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CustodyDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CashAccountIDNavigation = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CashAccountID1 = table.Column<int>(type: "int", nullable: true),
                    CashTransactionID1 = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Custodies", x => x.CustodyID);
                    table.ForeignKey(
                        name: "FK_Custodies_CashAccounts_CashAccountID1",
                        column: x => x.CashAccountID1,
                        principalTable: "CashAccounts",
                        principalColumn: "CashAccountID");
                    table.ForeignKey(
                        name: "FK_Custodies_CashTransactions_CashTransactionID1",
                        column: x => x.CashTransactionID1,
                        principalTable: "CashTransactions",
                        principalColumn: "CashTransactionID");
                    table.ForeignKey(
                        name: "FK_Custodies_Labs_LabID",
                        column: x => x.LabID,
                        principalTable: "Labs",
                        principalColumn: "LabID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExpenseCategories",
                columns: table => new
                {
                    ExpenseCategoryID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DefaultAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpenseCategories", x => x.ExpenseCategoryID);
                    table.ForeignKey(
                        name: "FK_ExpenseCategories_Labs_LabID",
                        column: x => x.LabID,
                        principalTable: "Labs",
                        principalColumn: "LabID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PurchasePayments",
                columns: table => new
                {
                    PurchasePaymentID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PurchaseID = table.Column<int>(type: "int", nullable: false),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Method = table.Column<int>(type: "int", nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CashAccountID = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CashTransactionID = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    PaymentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CashAccountIDNavigation = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CashAccountID1 = table.Column<int>(type: "int", nullable: true),
                    CashTransactionID1 = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchasePayments", x => x.PurchasePaymentID);
                    table.ForeignKey(
                        name: "FK_PurchasePayments_CashAccounts_CashAccountID1",
                        column: x => x.CashAccountID1,
                        principalTable: "CashAccounts",
                        principalColumn: "CashAccountID");
                    table.ForeignKey(
                        name: "FK_PurchasePayments_CashTransactions_CashTransactionID1",
                        column: x => x.CashTransactionID1,
                        principalTable: "CashTransactions",
                        principalColumn: "CashTransactionID");
                    table.ForeignKey(
                        name: "FK_PurchasePayments_Labs_LabID",
                        column: x => x.LabID,
                        principalTable: "Labs",
                        principalColumn: "LabID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SalaryPayments",
                columns: table => new
                {
                    SalaryPaymentID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    EmployeeID = table.Column<int>(type: "int", nullable: false),
                    PaymentType = table.Column<int>(type: "int", nullable: false),
                    PeriodYear = table.Column<int>(type: "int", nullable: false),
                    PeriodMonth = table.Column<int>(type: "int", nullable: false),
                    BasicSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Allowances = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Deductions = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NetAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CashAccountID = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CashTransactionID = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CashAccountID1 = table.Column<int>(type: "int", nullable: true),
                    CashTransactionID1 = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalaryPayments", x => x.SalaryPaymentID);
                    table.ForeignKey(
                        name: "FK_SalaryPayments_CashAccounts_CashAccountID1",
                        column: x => x.CashAccountID1,
                        principalTable: "CashAccounts",
                        principalColumn: "CashAccountID");
                    table.ForeignKey(
                        name: "FK_SalaryPayments_CashTransactions_CashTransactionID1",
                        column: x => x.CashTransactionID1,
                        principalTable: "CashTransactions",
                        principalColumn: "CashTransactionID");
                    table.ForeignKey(
                        name: "FK_SalaryPayments_Labs_LabID",
                        column: x => x.LabID,
                        principalTable: "Labs",
                        principalColumn: "LabID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Vouchers",
                columns: table => new
                {
                    VoucherID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CashAccountID = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CashTransactionID = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    VoucherDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CashAccountID1 = table.Column<int>(type: "int", nullable: true),
                    CashTransactionID1 = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vouchers", x => x.VoucherID);
                    table.ForeignKey(
                        name: "FK_Vouchers_CashAccounts_CashAccountID1",
                        column: x => x.CashAccountID1,
                        principalTable: "CashAccounts",
                        principalColumn: "CashAccountID");
                    table.ForeignKey(
                        name: "FK_Vouchers_CashTransactions_CashTransactionID1",
                        column: x => x.CashTransactionID1,
                        principalTable: "CashTransactions",
                        principalColumn: "CashTransactionID");
                    table.ForeignKey(
                        name: "FK_Vouchers_Labs_LabID",
                        column: x => x.LabID,
                        principalTable: "Labs",
                        principalColumn: "LabID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustodySettlements",
                columns: table => new
                {
                    SettlementID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustodyID = table.Column<int>(type: "int", nullable: false),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    AmountSpent = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AmountReturned = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ExpenseCategoryID = table.Column<int>(type: "int", nullable: true),
                    CashAccountID = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CashTransactionID = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    SettlementDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CashAccountIDNavigation = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CashTransactionID1 = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustodySettlements", x => x.SettlementID);
                    table.ForeignKey(
                        name: "FK_CustodySettlements_CashTransactions_CashTransactionID1",
                        column: x => x.CashTransactionID1,
                        principalTable: "CashTransactions",
                        principalColumn: "CashTransactionID");
                    table.ForeignKey(
                        name: "FK_CustodySettlements_Custodies_CustodyID",
                        column: x => x.CustodyID,
                        principalTable: "Custodies",
                        principalColumn: "CustodyID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CustodySettlements_ExpenseCategories_ExpenseCategoryID",
                        column: x => x.ExpenseCategoryID,
                        principalTable: "ExpenseCategories",
                        principalColumn: "ExpenseCategoryID");
                });

            migrationBuilder.CreateTable(
                name: "Expenses",
                columns: table => new
                {
                    ExpenseID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    ExpenseCategoryID = table.Column<int>(type: "int", nullable: false),
                    SupplierID = table.Column<int>(type: "int", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CashAccountID = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CustodyID = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ExpenseDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CashAccountID1 = table.Column<int>(type: "int", nullable: true),
                    CustodyID1 = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Expenses", x => x.ExpenseID);
                    table.ForeignKey(
                        name: "FK_Expenses_CashAccounts_CashAccountID1",
                        column: x => x.CashAccountID1,
                        principalTable: "CashAccounts",
                        principalColumn: "CashAccountID");
                    table.ForeignKey(
                        name: "FK_Expenses_Custodies_CustodyID1",
                        column: x => x.CustodyID1,
                        principalTable: "Custodies",
                        principalColumn: "CustodyID");
                    table.ForeignKey(
                        name: "FK_Expenses_ExpenseCategories_ExpenseCategoryID",
                        column: x => x.ExpenseCategoryID,
                        principalTable: "ExpenseCategories",
                        principalColumn: "ExpenseCategoryID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Expenses_Labs_LabID",
                        column: x => x.LabID,
                        principalTable: "Labs",
                        principalColumn: "LabID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Expenses_Suppliers_SupplierID",
                        column: x => x.SupplierID,
                        principalTable: "Suppliers",
                        principalColumn: "SupplierID");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CashTransactions_ExpenseID",
                table: "CashTransactions",
                column: "ExpenseID");

            migrationBuilder.CreateIndex(
                name: "IX_Custodies_CashAccountID1",
                table: "Custodies",
                column: "CashAccountID1");

            migrationBuilder.CreateIndex(
                name: "IX_Custodies_CashTransactionID1",
                table: "Custodies",
                column: "CashTransactionID1");

            migrationBuilder.CreateIndex(
                name: "IX_Custodies_LabID_CustodyDate",
                table: "Custodies",
                columns: new[] { "LabID", "CustodyDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CustodySettlements_CashTransactionID1",
                table: "CustodySettlements",
                column: "CashTransactionID1");

            migrationBuilder.CreateIndex(
                name: "IX_CustodySettlements_CustodyID_SettlementDate",
                table: "CustodySettlements",
                columns: new[] { "CustodyID", "SettlementDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CustodySettlements_ExpenseCategoryID",
                table: "CustodySettlements",
                column: "ExpenseCategoryID");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseCategories_LabID_Name",
                table: "ExpenseCategories",
                columns: new[] { "LabID", "Name" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_CashAccountID1",
                table: "Expenses",
                column: "CashAccountID1");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_CustodyID1",
                table: "Expenses",
                column: "CustodyID1");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_ExpenseCategoryID",
                table: "Expenses",
                column: "ExpenseCategoryID");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_LabID_ExpenseDate",
                table: "Expenses",
                columns: new[] { "LabID", "ExpenseDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_SupplierID",
                table: "Expenses",
                column: "SupplierID");

            migrationBuilder.CreateIndex(
                name: "IX_PurchasePayments_CashAccountID1",
                table: "PurchasePayments",
                column: "CashAccountID1");

            migrationBuilder.CreateIndex(
                name: "IX_PurchasePayments_CashTransactionID1",
                table: "PurchasePayments",
                column: "CashTransactionID1");

            migrationBuilder.CreateIndex(
                name: "IX_PurchasePayments_LabID_PurchaseID",
                table: "PurchasePayments",
                columns: new[] { "LabID", "PurchaseID" });

            migrationBuilder.CreateIndex(
                name: "IX_SalaryPayments_CashAccountID1",
                table: "SalaryPayments",
                column: "CashAccountID1");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryPayments_CashTransactionID1",
                table: "SalaryPayments",
                column: "CashTransactionID1");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryPayments_LabID_PeriodYear_PeriodMonth",
                table: "SalaryPayments",
                columns: new[] { "LabID", "PeriodYear", "PeriodMonth" });

            migrationBuilder.CreateIndex(
                name: "IX_Vouchers_CashAccountID1",
                table: "Vouchers",
                column: "CashAccountID1");

            migrationBuilder.CreateIndex(
                name: "IX_Vouchers_CashTransactionID1",
                table: "Vouchers",
                column: "CashTransactionID1");

            migrationBuilder.CreateIndex(
                name: "IX_Vouchers_LabID_VoucherDate",
                table: "Vouchers",
                columns: new[] { "LabID", "VoucherDate" });

            migrationBuilder.AddForeignKey(
                name: "FK_CashTransactions_Expenses_ExpenseID",
                table: "CashTransactions",
                column: "ExpenseID",
                principalTable: "Expenses",
                principalColumn: "ExpenseID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CashTransactions_Expenses_ExpenseID",
                table: "CashTransactions");

            migrationBuilder.DropTable(
                name: "CustodySettlements");

            migrationBuilder.DropTable(
                name: "Expenses");

            migrationBuilder.DropTable(
                name: "PurchasePayments");

            migrationBuilder.DropTable(
                name: "SalaryPayments");

            migrationBuilder.DropTable(
                name: "Vouchers");

            migrationBuilder.DropTable(
                name: "Custodies");

            migrationBuilder.DropTable(
                name: "ExpenseCategories");

            migrationBuilder.DropIndex(
                name: "IX_CashTransactions_ExpenseID",
                table: "CashTransactions");

            migrationBuilder.DropColumn(
                name: "ExpenseID",
                table: "CashTransactions");
        }
    }
}
