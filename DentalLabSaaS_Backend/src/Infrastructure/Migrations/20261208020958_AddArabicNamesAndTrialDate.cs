using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddArabicNamesAndTrialDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StageNameAr",
                table: "WorkStageTypes",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NameAr",
                table: "Units",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FirstNameAr",
                table: "Technicians",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastNameAr",
                table: "Technicians",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SupplierNameAr",
                table: "Suppliers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProductNameAr",
                table: "Products",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CategoryNameAr",
                table: "ProductCategories",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FirstNameAr",
                table: "Patients",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastNameAr",
                table: "Patients",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MaterialNameAr",
                table: "Materials",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AddressAr",
                table: "Labs",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CityAr",
                table: "Labs",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CountryAr",
                table: "Labs",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LabNameAr",
                table: "Labs",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OwnerNameAr",
                table: "Labs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrintFooterTextAr",
                table: "Labs",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrintHeaderTextAr",
                table: "Labs",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NameAr",
                table: "ExpenseCategories",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FirstNameAr",
                table: "Dentists",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastNameAr",
                table: "Dentists",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClinicNameAr",
                table: "Clinics",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NameAr",
                table: "CashAccounts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NameAr",
                table: "CaseTypes",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TrialDate",
                table: "Cases",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StageNameAr",
                table: "WorkStageTypes");

            migrationBuilder.DropColumn(
                name: "NameAr",
                table: "Units");

            migrationBuilder.DropColumn(
                name: "FirstNameAr",
                table: "Technicians");

            migrationBuilder.DropColumn(
                name: "LastNameAr",
                table: "Technicians");

            migrationBuilder.DropColumn(
                name: "SupplierNameAr",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "ProductNameAr",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "CategoryNameAr",
                table: "ProductCategories");

            migrationBuilder.DropColumn(
                name: "FirstNameAr",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "LastNameAr",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "MaterialNameAr",
                table: "Materials");

            migrationBuilder.DropColumn(
                name: "AddressAr",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "CityAr",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "CountryAr",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "LabNameAr",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "OwnerNameAr",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "PrintFooterTextAr",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "PrintHeaderTextAr",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "NameAr",
                table: "ExpenseCategories");

            migrationBuilder.DropColumn(
                name: "FirstNameAr",
                table: "Dentists");

            migrationBuilder.DropColumn(
                name: "LastNameAr",
                table: "Dentists");

            migrationBuilder.DropColumn(
                name: "ClinicNameAr",
                table: "Clinics");

            migrationBuilder.DropColumn(
                name: "NameAr",
                table: "CashAccounts");

            migrationBuilder.DropColumn(
                name: "NameAr",
                table: "CaseTypes");

            migrationBuilder.DropColumn(
                name: "TrialDate",
                table: "Cases");
        }
    }
}
