using System;
using System.Collections.Generic;
using System.Linq;
using Application.Common.Security;
using Domain.Enums;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Data-only migration that adds the workflow permissions introduced with the
    /// stage-assignment / trial / rework foundation to the built-in roles of an
    /// already provisioned database. It mirrors <c>SyncBuiltInRolePermissions</c> and
    /// only inserts missing claims, so custom role edits are preserved.
    /// </summary>
    public partial class SyncWorkflowRolePermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(BuildClaimSql());
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally a no-op: removing permissions could lock users out.
        }

        private static string BuildClaimSql()
        {
            var pairs = new List<(string Role, string Permission)>();

            foreach (var role in Enum.GetValues<UserRole>())
            {
                var roleName = role.ToString();
                foreach (var permission in RolePermissionDefaults.For(roleName).Distinct())
                    pairs.Add((roleName, permission));
            }

            var values = string.Join(",\n            ",
                pairs.Select(pair => $"(N'{Escape(pair.Role)}', N'{Escape(pair.Permission)}')"));

            return $@"
IF OBJECT_ID(N'[AspNetRoleClaims]', N'U') IS NOT NULL
BEGIN
    INSERT INTO [AspNetRoleClaims] ([RoleId], [ClaimType], [ClaimValue])
    SELECT r.[Id], N'{PermissionCatalog.ClaimType}', v.[Permission]
    FROM (VALUES
            {values}
    ) AS v([RoleName], [Permission])
    INNER JOIN [AspNetRoles] AS r
        ON r.[NormalizedName] = UPPER(v.[RoleName])
       AND r.[IsDeleted] = 0
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM [AspNetRoleClaims] AS c
        WHERE c.[RoleId] = r.[Id]
          AND c.[ClaimType] = N'{PermissionCatalog.ClaimType}'
          AND c.[ClaimValue] = v.[Permission]
    );
END";
        }

        private static string Escape(string value) => value.Replace("'", "''");
    }
}
