using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditLogPermissions : Migration
    {
        private const string AddPermissionsSql = @"
IF OBJECT_ID(N'[AspNetRoles]', N'U') IS NOT NULL
AND OBJECT_ID(N'[AspNetRoleClaims]', N'U') IS NOT NULL
BEGIN
    INSERT INTO [AspNetRoleClaims] ([RoleId], [ClaimType], [ClaimValue])
    SELECT r.[Id], N'permission', N'audit.view'
    FROM [AspNetRoles] AS r
    WHERE r.[Name] IN (N'LabAdmin', N'SysAdmin')
      AND NOT EXISTS
      (
          SELECT 1
          FROM [AspNetRoleClaims] AS rc
          WHERE rc.[RoleId] = r.[Id]
            AND rc.[ClaimType] = N'permission'
            AND rc.[ClaimValue] IN (N'audit.view', N'*')
      );
END";

        private const string RemovePermissionsSql = @"
IF OBJECT_ID(N'[AspNetRoles]', N'U') IS NOT NULL
AND OBJECT_ID(N'[AspNetRoleClaims]', N'U') IS NOT NULL
BEGIN
    DELETE rc
    FROM [AspNetRoleClaims] AS rc
    INNER JOIN [AspNetRoles] AS r ON r.[Id] = rc.[RoleId]
    WHERE r.[Name] IN (N'LabAdmin', N'SysAdmin')
      AND rc.[ClaimType] = N'permission'
      AND rc.[ClaimValue] = N'audit.view';
END";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(AddPermissionsSql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(RemovePermissionsSql);
        }
    }
}
