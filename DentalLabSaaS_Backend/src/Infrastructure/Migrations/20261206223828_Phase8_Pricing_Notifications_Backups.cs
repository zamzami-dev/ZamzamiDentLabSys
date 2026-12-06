using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase8_Pricing_Notifications_Backups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CaseTypeID",
                table: "Cases",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TechnicianWageCap",
                table: "Cases",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CaseTypes",
                columns: table => new
                {
                    CaseTypeID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaseTypes", x => x.CaseTypeID);
                    table.ForeignKey(
                        name: "FK_CaseTypes_Labs_LabID",
                        column: x => x.LabID,
                        principalTable: "Labs",
                        principalColumn: "LabID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NotificationPreferences",
                columns: table => new
                {
                    NotificationPreferenceID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserID = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    InAppEnabled = table.Column<bool>(type: "bit", nullable: false),
                    EmailEnabled = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationPreferences", x => x.NotificationPreferenceID);
                    table.ForeignKey(
                        name: "FK_NotificationPreferences_AspNetUsers_UserID",
                        column: x => x.UserID,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    RefreshTokenID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserID = table.Column<int>(type: "int", nullable: false),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReplacedByTokenHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedByIp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.RefreshTokenID);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_AspNetUsers_UserID",
                        column: x => x.UserID,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TechnicianPricingPolicies",
                columns: table => new
                {
                    PolicyID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    TechnicianID = table.Column<int>(type: "int", nullable: true),
                    CaseTypeID = table.Column<int>(type: "int", nullable: true),
                    StageTypeID = table.Column<int>(type: "int", nullable: false),
                    WageType = table.Column<int>(type: "int", nullable: false),
                    Unit = table.Column<int>(type: "int", nullable: false),
                    Basis = table.Column<int>(type: "int", nullable: false),
                    Rate = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EffectiveFrom = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EffectiveTo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TechnicianPricingPolicies", x => x.PolicyID);
                    table.ForeignKey(
                        name: "FK_TechnicianPricingPolicies_CaseTypes_CaseTypeID",
                        column: x => x.CaseTypeID,
                        principalTable: "CaseTypes",
                        principalColumn: "CaseTypeID");
                    table.ForeignKey(
                        name: "FK_TechnicianPricingPolicies_Labs_LabID",
                        column: x => x.LabID,
                        principalTable: "Labs",
                        principalColumn: "LabID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TechnicianPricingPolicies_Technicians_TechnicianID",
                        column: x => x.TechnicianID,
                        principalTable: "Technicians",
                        principalColumn: "TechnicianID");
                    table.ForeignKey(
                        name: "FK_TechnicianPricingPolicies_WorkStageTypes_StageTypeID",
                        column: x => x.StageTypeID,
                        principalTable: "WorkStageTypes",
                        principalColumn: "StageTypeID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CaseStageLogs",
                columns: table => new
                {
                    StageLogID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    CaseID = table.Column<int>(type: "int", nullable: false),
                    CaseStepID = table.Column<int>(type: "int", nullable: true),
                    StageTypeID = table.Column<int>(type: "int", nullable: false),
                    TechnicianID = table.Column<int>(type: "int", nullable: false),
                    CaseTypeID = table.Column<int>(type: "int", nullable: true),
                    PolicyID = table.Column<int>(type: "int", nullable: true),
                    WageType = table.Column<int>(type: "int", nullable: false),
                    Unit = table.Column<int>(type: "int", nullable: false),
                    Basis = table.Column<int>(type: "int", nullable: false),
                    BaseAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Rate = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CalculatedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsRework = table.Column<bool>(type: "bit", nullable: false),
                    FaultSide = table.Column<int>(type: "int", nullable: true),
                    ReworkFactor = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FinalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AccrualStatus = table.Column<int>(type: "int", nullable: false),
                    AccruedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaseStageLogs", x => x.StageLogID);
                    table.ForeignKey(
                        name: "FK_CaseStageLogs_CaseSteps_CaseStepID",
                        column: x => x.CaseStepID,
                        principalTable: "CaseSteps",
                        principalColumn: "StepID");
                    table.ForeignKey(
                        name: "FK_CaseStageLogs_CaseTypes_CaseTypeID",
                        column: x => x.CaseTypeID,
                        principalTable: "CaseTypes",
                        principalColumn: "CaseTypeID");
                    table.ForeignKey(
                        name: "FK_CaseStageLogs_Cases_CaseID",
                        column: x => x.CaseID,
                        principalTable: "Cases",
                        principalColumn: "CaseID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CaseStageLogs_Labs_LabID",
                        column: x => x.LabID,
                        principalTable: "Labs",
                        principalColumn: "LabID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CaseStageLogs_TechnicianPricingPolicies_PolicyID",
                        column: x => x.PolicyID,
                        principalTable: "TechnicianPricingPolicies",
                        principalColumn: "PolicyID");
                    table.ForeignKey(
                        name: "FK_CaseStageLogs_Technicians_TechnicianID",
                        column: x => x.TechnicianID,
                        principalTable: "Technicians",
                        principalColumn: "TechnicianID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CaseStageLogs_WorkStageTypes_StageTypeID",
                        column: x => x.StageTypeID,
                        principalTable: "WorkStageTypes",
                        principalColumn: "StageTypeID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cases_CaseTypeID",
                table: "Cases",
                column: "CaseTypeID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseStageLogs_CaseID",
                table: "CaseStageLogs",
                column: "CaseID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseStageLogs_CaseStepID",
                table: "CaseStageLogs",
                column: "CaseStepID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseStageLogs_CaseTypeID",
                table: "CaseStageLogs",
                column: "CaseTypeID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseStageLogs_LabID",
                table: "CaseStageLogs",
                column: "LabID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseStageLogs_PolicyID",
                table: "CaseStageLogs",
                column: "PolicyID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseStageLogs_StageTypeID",
                table: "CaseStageLogs",
                column: "StageTypeID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseStageLogs_TechnicianID",
                table: "CaseStageLogs",
                column: "TechnicianID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseTypes_LabID",
                table: "CaseTypes",
                column: "LabID");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationPreferences_UserID",
                table: "NotificationPreferences",
                column: "UserID");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserID",
                table: "RefreshTokens",
                column: "UserID");

            migrationBuilder.CreateIndex(
                name: "IX_TechnicianPricingPolicies_CaseTypeID",
                table: "TechnicianPricingPolicies",
                column: "CaseTypeID");

            migrationBuilder.CreateIndex(
                name: "IX_TechnicianPricingPolicies_LabID",
                table: "TechnicianPricingPolicies",
                column: "LabID");

            migrationBuilder.CreateIndex(
                name: "IX_TechnicianPricingPolicies_StageTypeID",
                table: "TechnicianPricingPolicies",
                column: "StageTypeID");

            migrationBuilder.CreateIndex(
                name: "IX_TechnicianPricingPolicies_TechnicianID",
                table: "TechnicianPricingPolicies",
                column: "TechnicianID");

            migrationBuilder.AddForeignKey(
                name: "FK_Cases_CaseTypes_CaseTypeID",
                table: "Cases",
                column: "CaseTypeID",
                principalTable: "CaseTypes",
                principalColumn: "CaseTypeID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cases_CaseTypes_CaseTypeID",
                table: "Cases");

            migrationBuilder.DropTable(
                name: "CaseStageLogs");

            migrationBuilder.DropTable(
                name: "NotificationPreferences");

            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DropTable(
                name: "TechnicianPricingPolicies");

            migrationBuilder.DropTable(
                name: "CaseTypes");

            migrationBuilder.DropIndex(
                name: "IX_Cases_CaseTypeID",
                table: "Cases");

            migrationBuilder.DropColumn(
                name: "CaseTypeID",
                table: "Cases");

            migrationBuilder.DropColumn(
                name: "TechnicianWageCap",
                table: "Cases");
        }
    }
}
