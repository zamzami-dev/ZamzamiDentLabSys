using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCaseRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CaseRequests",
                columns: table => new
                {
                    CaseRequestID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    RequestNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ClinicID = table.Column<int>(type: "int", nullable: false),
                    DentistID = table.Column<int>(type: "int", nullable: false),
                    PatientID = table.Column<int>(type: "int", nullable: true),
                    PatientNameFree = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RequestedByUserID = table.Column<int>(type: "int", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    ImpressionType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    ClinicalNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SpecialInstructions = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    RejectionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReviewedByUserID = table.Column<int>(type: "int", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CaseID = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaseRequests", x => x.CaseRequestID);
                    table.ForeignKey(
                        name: "FK_CaseRequests_AspNetUsers_RequestedByUserID",
                        column: x => x.RequestedByUserID,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CaseRequests_AspNetUsers_ReviewedByUserID",
                        column: x => x.ReviewedByUserID,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CaseRequests_Cases_CaseID",
                        column: x => x.CaseID,
                        principalTable: "Cases",
                        principalColumn: "CaseID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CaseRequests_Clinics_ClinicID",
                        column: x => x.ClinicID,
                        principalTable: "Clinics",
                        principalColumn: "ClinicID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CaseRequests_Dentists_DentistID",
                        column: x => x.DentistID,
                        principalTable: "Dentists",
                        principalColumn: "DentistID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CaseRequests_Labs_LabID",
                        column: x => x.LabID,
                        principalTable: "Labs",
                        principalColumn: "LabID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CaseRequests_Patients_PatientID",
                        column: x => x.PatientID,
                        principalTable: "Patients",
                        principalColumn: "PatientID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CaseRequestAttachments",
                columns: table => new
                {
                    AttachmentID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CaseRequestID = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    StoredFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaseRequestAttachments", x => x.AttachmentID);
                    table.ForeignKey(
                        name: "FK_CaseRequestAttachments_CaseRequests_CaseRequestID",
                        column: x => x.CaseRequestID,
                        principalTable: "CaseRequests",
                        principalColumn: "CaseRequestID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CaseRequestItems",
                columns: table => new
                {
                    CaseRequestItemID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CaseRequestID = table.Column<int>(type: "int", nullable: false),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    ToothNumbers = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ShadeID = table.Column<int>(type: "int", nullable: true),
                    ShadeNote = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Quantity = table.Column<byte>(type: "tinyint", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SortOrder = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaseRequestItems", x => x.CaseRequestItemID);
                    table.ForeignKey(
                        name: "FK_CaseRequestItems_CaseRequests_CaseRequestID",
                        column: x => x.CaseRequestID,
                        principalTable: "CaseRequests",
                        principalColumn: "CaseRequestID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CaseRequestItems_Products_ProductID",
                        column: x => x.ProductID,
                        principalTable: "Products",
                        principalColumn: "ProductID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CaseRequestItems_ShadeGuides_ShadeID",
                        column: x => x.ShadeID,
                        principalTable: "ShadeGuides",
                        principalColumn: "ShadeID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CaseRequestAttachments_CaseRequestID",
                table: "CaseRequestAttachments",
                column: "CaseRequestID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseRequestItems_CaseRequestID",
                table: "CaseRequestItems",
                column: "CaseRequestID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseRequestItems_ProductID",
                table: "CaseRequestItems",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseRequestItems_ShadeID",
                table: "CaseRequestItems",
                column: "ShadeID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseRequests_CaseID",
                table: "CaseRequests",
                column: "CaseID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseRequests_ClinicID",
                table: "CaseRequests",
                column: "ClinicID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseRequests_DentistID_Status",
                table: "CaseRequests",
                columns: new[] { "DentistID", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_CaseRequests_LabID_RequestNumber",
                table: "CaseRequests",
                columns: new[] { "LabID", "RequestNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CaseRequests_LabID_Status_SubmittedAt",
                table: "CaseRequests",
                columns: new[] { "LabID", "Status", "SubmittedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CaseRequests_PatientID",
                table: "CaseRequests",
                column: "PatientID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseRequests_RequestedByUserID",
                table: "CaseRequests",
                column: "RequestedByUserID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseRequests_ReviewedByUserID",
                table: "CaseRequests",
                column: "ReviewedByUserID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CaseRequestAttachments");

            migrationBuilder.DropTable(
                name: "CaseRequestItems");

            migrationBuilder.DropTable(
                name: "CaseRequests");
        }
    }
}
