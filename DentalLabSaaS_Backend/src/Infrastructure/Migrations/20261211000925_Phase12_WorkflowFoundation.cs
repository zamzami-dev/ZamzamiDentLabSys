using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase12_WorkflowFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReworkRequests_AspNetUsers_RequestedByUserId",
                table: "ReworkRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ReworkRequests_Cases_OriginalCaseID",
                table: "ReworkRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ReworkRequests_Labs_LabID",
                table: "ReworkRequests");

            migrationBuilder.DropIndex(
                name: "IX_ReworkRequests_LabID",
                table: "ReworkRequests");

            migrationBuilder.DropIndex(
                name: "IX_CaseSteps_CaseID",
                table: "CaseSteps");

            migrationBuilder.DropIndex(
                name: "IX_CaseSteps_TechnicianID",
                table: "CaseSteps");

            migrationBuilder.RenameColumn(
                name: "RequestedByUserId",
                table: "ReworkRequests",
                newName: "RequestedByUserID");

            migrationBuilder.DropColumn(
                name: "RequestedBy",
                table: "ReworkRequests");

            migrationBuilder.AddColumn<int>(
                name: "SourceTrialID",
                table: "ReworkRequests",
                type: "int",
                nullable: true);

            migrationBuilder.RenameIndex(
                name: "IX_ReworkRequests_RequestedByUserId",
                table: "ReworkRequests",
                newName: "IX_ReworkRequests_RequestedByUserID");

            migrationBuilder.AlterColumn<string>(
                name: "StageNameAr",
                table: "WorkStageTypes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "StageName",
                table: "WorkStageTypes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "Phase",
                table: "WorkStageTypes",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Any");

            migrationBuilder.AlterColumn<decimal>(
                name: "ReworkCost",
                table: "ReworkRequests",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                table: "ReworkRequests",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "ReworkRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ApprovedByUserID",
                table: "ReworkRequests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DueAt",
                table: "ReworkRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectedReason",
                table: "ReworkRequests",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Scope",
                table: "ReworkRequests",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "SelectedAndLater");

            migrationBuilder.AddColumn<int>(
                name: "TrialSlaDays",
                table: "Labs",
                type: "int",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AlterColumn<string>(
                name: "Remarks",
                table: "CaseSteps",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AssignedAt",
                table: "CaseSteps",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AssignedByUserID",
                table: "CaseSteps",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AttemptNumber",
                table: "CaseSteps",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<DateTime>(
                name: "DueAt",
                table: "CaseSteps",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CurrentTrialRound",
                table: "Cases",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "TrialRequired",
                table: "Cases",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TrialStatus",
                table: "Cases",
                type: "nvarchar(25)",
                maxLength: 25,
                nullable: false,
                defaultValue: "NotRequired");

            migrationBuilder.CreateTable(
                name: "CaseTrials",
                columns: table => new
                {
                    TrialID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    CaseID = table.Column<int>(type: "int", nullable: false),
                    RoundNumber = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SentByUserID = table.Column<int>(type: "int", nullable: true),
                    ResponseDueAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecisionAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecisionByUserID = table.Column<int>(type: "int", nullable: true),
                    DecisionNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ReworkRequestID = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaseTrials", x => x.TrialID);
                    table.ForeignKey(
                        name: "FK_CaseTrials_AspNetUsers_DecisionByUserID",
                        column: x => x.DecisionByUserID,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_CaseTrials_AspNetUsers_SentByUserID",
                        column: x => x.SentByUserID,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_CaseTrials_Cases_CaseID",
                        column: x => x.CaseID,
                        principalTable: "Cases",
                        principalColumn: "CaseID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CaseTrials_Labs_LabID",
                        column: x => x.LabID,
                        principalTable: "Labs",
                        principalColumn: "LabID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReworkRequestSteps",
                columns: table => new
                {
                    ReworkRequestStepID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReworkID = table.Column<int>(type: "int", nullable: false),
                    CaseStepID = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReworkRequestSteps", x => x.ReworkRequestStepID);
                    table.ForeignKey(
                        name: "FK_ReworkRequestSteps_CaseSteps_CaseStepID",
                        column: x => x.CaseStepID,
                        principalTable: "CaseSteps",
                        principalColumn: "StepID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReworkRequestSteps_ReworkRequests_ReworkID",
                        column: x => x.ReworkID,
                        principalTable: "ReworkRequests",
                        principalColumn: "ReworkID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CaseEvents",
                columns: table => new
                {
                    EventID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    CaseID = table.Column<int>(type: "int", nullable: false),
                    CaseStepID = table.Column<int>(type: "int", nullable: true),
                    CaseTrialID = table.Column<int>(type: "int", nullable: true),
                    ReworkID = table.Column<int>(type: "int", nullable: true),
                    EventType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    FromStatus = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    ToStatus = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    PerformedByUserID = table.Column<int>(type: "int", nullable: true),
                    PerformedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaseEvents", x => x.EventID);
                    table.ForeignKey(
                        name: "FK_CaseEvents_AspNetUsers_PerformedByUserID",
                        column: x => x.PerformedByUserID,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_CaseEvents_CaseSteps_CaseStepID",
                        column: x => x.CaseStepID,
                        principalTable: "CaseSteps",
                        principalColumn: "StepID",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_CaseEvents_CaseTrials_CaseTrialID",
                        column: x => x.CaseTrialID,
                        principalTable: "CaseTrials",
                        principalColumn: "TrialID",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_CaseEvents_Cases_CaseID",
                        column: x => x.CaseID,
                        principalTable: "Cases",
                        principalColumn: "CaseID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CaseEvents_Labs_LabID",
                        column: x => x.LabID,
                        principalTable: "Labs",
                        principalColumn: "LabID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CaseEvents_ReworkRequests_ReworkID",
                        column: x => x.ReworkID,
                        principalTable: "ReworkRequests",
                        principalColumn: "ReworkID",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReworkRequests_ApprovedByUserID",
                table: "ReworkRequests",
                column: "ApprovedByUserID");

            migrationBuilder.CreateIndex(
                name: "IX_ReworkRequests_LabID_Status_RequestDate",
                table: "ReworkRequests",
                columns: new[] { "LabID", "Status", "RequestDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ReworkRequests_SourceTrialID",
                table: "ReworkRequests",
                column: "SourceTrialID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseSteps_AssignedByUserID",
                table: "CaseSteps",
                column: "AssignedByUserID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseSteps_CaseID_ItemID_SortOrder",
                table: "CaseSteps",
                columns: new[] { "CaseID", "ItemID", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_CaseSteps_TechnicianID_Status_DueAt",
                table: "CaseSteps",
                columns: new[] { "TechnicianID", "Status", "DueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CaseEvents_CaseID_PerformedAt",
                table: "CaseEvents",
                columns: new[] { "CaseID", "PerformedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CaseEvents_CaseStepID_PerformedAt",
                table: "CaseEvents",
                columns: new[] { "CaseStepID", "PerformedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CaseEvents_CaseTrialID",
                table: "CaseEvents",
                column: "CaseTrialID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseEvents_LabID",
                table: "CaseEvents",
                column: "LabID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseEvents_PerformedByUserID",
                table: "CaseEvents",
                column: "PerformedByUserID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseEvents_ReworkID",
                table: "CaseEvents",
                column: "ReworkID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseTrials_CaseID_RoundNumber",
                table: "CaseTrials",
                columns: new[] { "CaseID", "RoundNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CaseTrials_CaseID_Status",
                table: "CaseTrials",
                columns: new[] { "CaseID", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_CaseTrials_DecisionByUserID",
                table: "CaseTrials",
                column: "DecisionByUserID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseTrials_LabID",
                table: "CaseTrials",
                column: "LabID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseTrials_SentByUserID",
                table: "CaseTrials",
                column: "SentByUserID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseTrials_Status_ResponseDueAt",
                table: "CaseTrials",
                columns: new[] { "Status", "ResponseDueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ReworkRequestSteps_CaseStepID",
                table: "ReworkRequestSteps",
                column: "CaseStepID");

            migrationBuilder.CreateIndex(
                name: "IX_ReworkRequestSteps_ReworkID_CaseStepID",
                table: "ReworkRequestSteps",
                columns: new[] { "ReworkID", "CaseStepID" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CaseSteps_AspNetUsers_AssignedByUserID",
                table: "CaseSteps",
                column: "AssignedByUserID",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ReworkRequests_AspNetUsers_ApprovedByUserID",
                table: "ReworkRequests",
                column: "ApprovedByUserID",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_ReworkRequests_AspNetUsers_RequestedByUserID",
                table: "ReworkRequests",
                column: "RequestedByUserID",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_ReworkRequests_CaseTrials_SourceTrialID",
                table: "ReworkRequests",
                column: "SourceTrialID",
                principalTable: "CaseTrials",
                principalColumn: "TrialID");

            migrationBuilder.AddForeignKey(
                name: "FK_ReworkRequests_Cases_OriginalCaseID",
                table: "ReworkRequests",
                column: "OriginalCaseID",
                principalTable: "Cases",
                principalColumn: "CaseID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReworkRequests_Labs_LabID",
                table: "ReworkRequests",
                column: "LabID",
                principalTable: "Labs",
                principalColumn: "LabID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CaseSteps_AspNetUsers_AssignedByUserID",
                table: "CaseSteps");

            migrationBuilder.DropForeignKey(
                name: "FK_ReworkRequests_AspNetUsers_ApprovedByUserID",
                table: "ReworkRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ReworkRequests_AspNetUsers_RequestedByUserID",
                table: "ReworkRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ReworkRequests_CaseTrials_SourceTrialID",
                table: "ReworkRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ReworkRequests_Cases_OriginalCaseID",
                table: "ReworkRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ReworkRequests_Labs_LabID",
                table: "ReworkRequests");

            migrationBuilder.DropTable(
                name: "CaseEvents");

            migrationBuilder.DropTable(
                name: "ReworkRequestSteps");

            migrationBuilder.DropTable(
                name: "CaseTrials");

            migrationBuilder.DropIndex(
                name: "IX_ReworkRequests_ApprovedByUserID",
                table: "ReworkRequests");

            migrationBuilder.DropIndex(
                name: "IX_ReworkRequests_LabID_Status_RequestDate",
                table: "ReworkRequests");

            migrationBuilder.DropIndex(
                name: "IX_ReworkRequests_SourceTrialID",
                table: "ReworkRequests");

            migrationBuilder.DropIndex(
                name: "IX_CaseSteps_AssignedByUserID",
                table: "CaseSteps");

            migrationBuilder.DropIndex(
                name: "IX_CaseSteps_CaseID_ItemID_SortOrder",
                table: "CaseSteps");

            migrationBuilder.DropIndex(
                name: "IX_CaseSteps_TechnicianID_Status_DueAt",
                table: "CaseSteps");

            migrationBuilder.DropColumn(
                name: "Phase",
                table: "WorkStageTypes");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "ReworkRequests");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserID",
                table: "ReworkRequests");

            migrationBuilder.DropColumn(
                name: "DueAt",
                table: "ReworkRequests");

            migrationBuilder.DropColumn(
                name: "RejectedReason",
                table: "ReworkRequests");

            migrationBuilder.DropColumn(
                name: "Scope",
                table: "ReworkRequests");

            migrationBuilder.DropColumn(
                name: "TrialSlaDays",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "AssignedAt",
                table: "CaseSteps");

            migrationBuilder.DropColumn(
                name: "AssignedByUserID",
                table: "CaseSteps");

            migrationBuilder.DropColumn(
                name: "AttemptNumber",
                table: "CaseSteps");

            migrationBuilder.DropColumn(
                name: "DueAt",
                table: "CaseSteps");

            migrationBuilder.DropColumn(
                name: "CurrentTrialRound",
                table: "Cases");

            migrationBuilder.DropColumn(
                name: "TrialRequired",
                table: "Cases");

            migrationBuilder.DropColumn(
                name: "TrialStatus",
                table: "Cases");

            migrationBuilder.RenameColumn(
                name: "RequestedByUserID",
                table: "ReworkRequests",
                newName: "RequestedByUserId");

            migrationBuilder.DropColumn(
                name: "SourceTrialID",
                table: "ReworkRequests");

            migrationBuilder.AddColumn<int>(
                name: "RequestedBy",
                table: "ReworkRequests",
                type: "int",
                nullable: true);

            migrationBuilder.RenameIndex(
                name: "IX_ReworkRequests_RequestedByUserID",
                table: "ReworkRequests",
                newName: "IX_ReworkRequests_RequestedByUserId");

            migrationBuilder.AlterColumn<string>(
                name: "StageNameAr",
                table: "WorkStageTypes",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "StageName",
                table: "WorkStageTypes",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<decimal>(
                name: "ReworkCost",
                table: "ReworkRequests",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldDefaultValue: 0m);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                table: "ReworkRequests",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Remarks",
                table: "CaseSteps",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReworkRequests_LabID",
                table: "ReworkRequests",
                column: "LabID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseSteps_CaseID",
                table: "CaseSteps",
                column: "CaseID");

            migrationBuilder.CreateIndex(
                name: "IX_CaseSteps_TechnicianID",
                table: "CaseSteps",
                column: "TechnicianID");

            migrationBuilder.AddForeignKey(
                name: "FK_ReworkRequests_AspNetUsers_RequestedByUserId",
                table: "ReworkRequests",
                column: "RequestedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ReworkRequests_Cases_OriginalCaseID",
                table: "ReworkRequests",
                column: "OriginalCaseID",
                principalTable: "Cases",
                principalColumn: "CaseID",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ReworkRequests_Labs_LabID",
                table: "ReworkRequests",
                column: "LabID",
                principalTable: "Labs",
                principalColumn: "LabID",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
