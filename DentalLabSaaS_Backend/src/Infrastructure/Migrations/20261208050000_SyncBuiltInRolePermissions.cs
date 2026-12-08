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
    /// Data-only migration that brings existing databases in line with the built-in
    /// roles and their default permissions. It creates any missing roles from
    /// <see cref="UserRole"/> (for example QualityControl) and merges the default
    /// permission claims defined in <see cref="RolePermissionDefaults"/> without
    /// removing customisations. Needed because the demo seeder only runs in
    /// Development; production databases would otherwise never receive new
    /// permissions such as <c>cases.steps</c>, <c>cases.assign</c> or <c>qc.approve</c>.
    /// </summary>
    public partial class SyncBuiltInRolePermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(BuildRoleSql());
            migrationBuilder.Sql(BuildClaimSql());
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally a no-op: removing roles or permissions could lock users
            // out and break existing customisations.
        }

        private static string BuildRoleSql()
        {
            var roleNames = Enum.GetValues<UserRole>()
                .Select(role => role.ToString())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var values = string.Join(",\n            ",
                roleNames.Select(name => $"(N'{Escape(name)}')"));

            return $@"
IF OBJECT_ID(N'[AspNetRoles]', N'U') IS NOT NULL
BEGIN
    INSERT INTO [AspNetRoles] ([Name], [NormalizedName], [ConcurrencyStamp], [IsActive], [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT v.[Name], UPPER(v.[Name]), CONVERT(nvarchar(36), NEWID()), 1, 0, SYSUTCDATETIME(), SYSUTCDATETIME()
    FROM (VALUES
            {values}
    ) AS v([Name])
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM [AspNetRoles] AS r
        WHERE r.[NormalizedName] = UPPER(v.[Name])
    );
END";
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
