using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase9_Notification_Rules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notifications_LabID",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserID_IsRead_CreatedAt",
                table: "Notifications");

            migrationBuilder.AddColumn<string>(
                name: "DedupeKey",
                table: "Notifications",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RuleID",
                table: "Notifications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TemplateData",
                table: "Notifications",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TemplateKey",
                table: "Notifications",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            // Notifications used to be lab-wide (UserID = NULL) with a single shared
            // read flag. Fan them out into one row per active lab user so every user
            // gets an independent read state, then remove the old shared rows.
            migrationBuilder.Sql(@"
INSERT INTO [Notifications]
    ([LabID], [UserID], [Type], [Title], [Body], [RelatedEntity], [RelatedID],
     [IsRead], [RuleID], [TemplateKey], [TemplateData], [DedupeKey], [CreatedAt], [UpdatedAt])
SELECT n.[LabID], u.[Id], n.[Type], n.[Title], n.[Body], n.[RelatedEntity], n.[RelatedID],
       n.[IsRead], n.[RuleID], n.[TemplateKey], n.[TemplateData], NULL, n.[CreatedAt], n.[UpdatedAt]
FROM [Notifications] AS n
INNER JOIN [AspNetUsers] AS u ON u.[LabID] = n.[LabID]
WHERE n.[UserID] IS NULL
  AND n.[LabID] IS NOT NULL
  AND u.[IsActive] = 1
  AND u.[IsDeleted] = 0
  AND NOT EXISTS (
      SELECT 1 FROM [Notifications] AS x
      WHERE x.[UserID] = u.[Id]
        AND x.[LabID] = n.[LabID]
        AND x.[Type] = n.[Type]
        AND x.[CreatedAt] = n.[CreatedAt]
        AND ISNULL(x.[Title], '') = ISNULL(n.[Title], '')
  );

DELETE FROM [Notifications] WHERE [UserID] IS NULL;
");

            migrationBuilder.CreateTable(
                name: "NotificationRules",
                columns: table => new
                {
                    NotificationRuleID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LabID = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    InAppEnabled = table.Column<bool>(type: "bit", nullable: false),
                    EmailEnabled = table.Column<bool>(type: "bit", nullable: false),
                    SmsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    WhatsAppEnabled = table.Column<bool>(type: "bit", nullable: false),
                    IsCritical = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationRules", x => x.NotificationRuleID);
                    table.ForeignKey(
                        name: "FK_NotificationRules_Labs_LabID",
                        column: x => x.LabID,
                        principalTable: "Labs",
                        principalColumn: "LabID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NotificationRuleTargets",
                columns: table => new
                {
                    NotificationRuleTargetID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NotificationRuleID = table.Column<int>(type: "int", nullable: false),
                    TargetType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RoleID = table.Column<int>(type: "int", nullable: true),
                    UserID = table.Column<int>(type: "int", nullable: true),
                    PermissionKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationRuleTargets", x => x.NotificationRuleTargetID);
                    table.ForeignKey(
                        name: "FK_NotificationRuleTargets_AspNetRoles_RoleID",
                        column: x => x.RoleID,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NotificationRuleTargets_AspNetUsers_UserID",
                        column: x => x.UserID,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NotificationRuleTargets_NotificationRules_NotificationRuleID",
                        column: x => x.NotificationRuleID,
                        principalTable: "NotificationRules",
                        principalColumn: "NotificationRuleID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_LabID_UserID_DedupeKey",
                table: "Notifications",
                columns: new[] { "LabID", "UserID", "DedupeKey" },
                unique: true,
                filter: "[DedupeKey] IS NOT NULL AND [UserID] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_LabID_UserID_IsRead_CreatedAt",
                table: "Notifications",
                columns: new[] { "LabID", "UserID", "IsRead", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_RuleID",
                table: "Notifications",
                column: "RuleID");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserID",
                table: "Notifications",
                column: "UserID");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationRules_LabID_Type_IsActive",
                table: "NotificationRules",
                columns: new[] { "LabID", "Type", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationRuleTargets_NotificationRuleID_TargetType",
                table: "NotificationRuleTargets",
                columns: new[] { "NotificationRuleID", "TargetType" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationRuleTargets_RoleID",
                table: "NotificationRuleTargets",
                column: "RoleID");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationRuleTargets_UserID",
                table: "NotificationRuleTargets",
                column: "UserID");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_NotificationRules_RuleID",
                table: "Notifications",
                column: "RuleID",
                principalTable: "NotificationRules",
                principalColumn: "NotificationRuleID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_NotificationRules_RuleID",
                table: "Notifications");

            migrationBuilder.DropTable(
                name: "NotificationRuleTargets");

            migrationBuilder.DropTable(
                name: "NotificationRules");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_LabID_UserID_DedupeKey",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_LabID_UserID_IsRead_CreatedAt",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_RuleID",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserID",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "DedupeKey",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "RuleID",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "TemplateData",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "TemplateKey",
                table: "Notifications");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_LabID",
                table: "Notifications",
                column: "LabID");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserID_IsRead_CreatedAt",
                table: "Notifications",
                columns: new[] { "UserID", "IsRead", "CreatedAt" });
        }
    }
}
