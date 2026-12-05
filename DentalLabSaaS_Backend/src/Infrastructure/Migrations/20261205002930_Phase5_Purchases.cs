using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase5_Purchases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_Labs_LabID",
                table: "Purchases");

            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_Suppliers_SupplierID",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_LabID",
                table: "Purchases");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                table: "Purchases",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "InvoiceNumber",
                table: "Purchases",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "Purchases",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DueDate",
                table: "Purchases",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Purchases",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PurchaseNumber",
                table: "Purchases",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "ReceivedAt",
                table: "Purchases",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReceivedByUserID",
                table: "Purchases",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "Purchases",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_LabID_PurchaseDate",
                table: "Purchases",
                columns: new[] { "LabID", "PurchaseDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_LabID_PurchaseNumber",
                table: "Purchases",
                columns: new[] { "LabID", "PurchaseNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchasePayments_PurchaseID",
                table: "PurchasePayments",
                column: "PurchaseID");

            migrationBuilder.AddForeignKey(
                name: "FK_PurchasePayments_Purchases_PurchaseID",
                table: "PurchasePayments",
                column: "PurchaseID",
                principalTable: "Purchases",
                principalColumn: "PurchaseID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_Labs_LabID",
                table: "Purchases",
                column: "LabID",
                principalTable: "Labs",
                principalColumn: "LabID");

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_Suppliers_SupplierID",
                table: "Purchases",
                column: "SupplierID",
                principalTable: "Suppliers",
                principalColumn: "SupplierID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PurchasePayments_Purchases_PurchaseID",
                table: "PurchasePayments");

            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_Labs_LabID",
                table: "Purchases");

            migrationBuilder.DropForeignKey(
                name: "FK_Purchases_Suppliers_SupplierID",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_LabID_PurchaseDate",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_Purchases_LabID_PurchaseNumber",
                table: "Purchases");

            migrationBuilder.DropIndex(
                name: "IX_PurchasePayments_PurchaseID",
                table: "PurchasePayments");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "DueDate",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "PurchaseNumber",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "ReceivedAt",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "ReceivedByUserID",
                table: "Purchases");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Purchases");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                table: "Purchases",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "InvoiceNumber",
                table: "Purchases",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Purchases_LabID",
                table: "Purchases",
                column: "LabID");

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_Labs_LabID",
                table: "Purchases",
                column: "LabID",
                principalTable: "Labs",
                principalColumn: "LabID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Purchases_Suppliers_SupplierID",
                table: "Purchases",
                column: "SupplierID",
                principalTable: "Suppliers",
                principalColumn: "SupplierID",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
