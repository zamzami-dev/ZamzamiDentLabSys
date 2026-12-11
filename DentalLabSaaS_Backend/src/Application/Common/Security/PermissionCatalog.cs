using System.Collections.Generic;
using System.Linq;

namespace Application.Common.Security
{
    /// <summary>
    /// Central catalogue of the permissions the API understands. Permissions are stored as
    /// role claims (ClaimType = <see cref="ClaimType"/>) in the existing AspNetRoleClaims table,
    /// so no schema migration is required.
    /// </summary>
    public static class PermissionCatalog
    {
        /// <summary>Claim type used for permission claims on roles and in the JWT.</summary>
        public const string ClaimType = "permission";

        /// <summary>Wildcard permission that grants every action.</summary>
        public const string FullAccess = "*";

        public sealed record Permission(string Module, string Action, string Key);

        public sealed record PermissionGroup(string Module, IReadOnlyList<Permission> Permissions);

        private static readonly Dictionary<string, string[]> ModuleActions = new()
        {
            ["dashboard"] = new[] { "view" },
            ["requests"] = new[] { "view", "create", "update", "review" },
            ["cases"] = new[] { "view", "create", "update", "delete", "assign", "steps", "return" },
            ["clinics"] = new[] { "view", "create", "update", "delete" },
            ["dentists"] = new[] { "view", "create", "update", "delete" },
            ["patients"] = new[] { "view", "create", "update", "delete" },
            ["products"] = new[] { "view", "create", "update", "delete" },
            ["units"] = new[] { "view", "create", "update", "delete" },
            ["materials"] = new[] { "view", "create", "update", "delete" },
            ["suppliers"] = new[] { "view", "create", "update", "delete" },
            ["inventory"] = new[] { "view", "update" },
            ["invoices"] = new[] { "view", "create", "update", "delete" },
            ["payments"] = new[] { "view", "create" },
            ["purchases"] = new[] { "view", "create", "update", "delete", "receive", "pay" },
            ["cash"] = new[] { "view", "create", "update" },
            ["vouchers"] = new[] { "view", "create", "update", "delete", "post" },
            ["expenses"] = new[] { "view", "create", "update", "delete" },
            ["salaries"] = new[] { "view", "create", "update", "pay" },
            ["custody"] = new[] { "view", "create", "update", "settle" },
            ["balances"] = new[] { "view" },
            ["technicians"] = new[] { "view", "create", "update", "delete" },
            ["workStages"] = new[] { "view", "create", "update", "delete" },
            ["caseTypes"] = new[] { "view", "create", "update", "delete" },
            ["pricing"] = new[] { "view", "create", "update", "delete" },
            ["qc"] = new[] { "approve" },
            ["delivery"] = new[] { "update" },
            ["rework"] = new[] { "view", "request", "approve" },
            ["trial"] = new[] { "view", "send", "approve" },
            ["auditLogs"] = new[] { "view" },
            ["notifications"] = new[] { "view", "update", "manage" },
            ["backups"] = new[] { "view", "create", "delete" },
            ["audit"] = new[] { "view" },
            ["reports"] = new[] { "view", "financial", "operations" },
            ["users"] = new[] { "view", "create", "update", "delete" },
            ["roles"] = new[] { "view", "create", "update", "delete" },
            ["settings"] = new[] { "view", "update" }
        };

        public static IReadOnlyList<Permission> All { get; } = ModuleActions
            .SelectMany(module => module.Value.Select(action => new Permission(module.Key, action, $"{module.Key}.{action}")))
            .ToList();

        public static IReadOnlyList<PermissionGroup> Groups { get; } = ModuleActions
            .Select(module => new PermissionGroup(
                module.Key,
                module.Value.Select(action => new Permission(module.Key, action, $"{module.Key}.{action}")).ToList()))
            .ToList();

        public static IReadOnlyCollection<string> AllKeys { get; } = All.Select(p => p.Key).ToList();

        public static bool IsValid(string permission)
        {
            return permission == FullAccess || AllKeys.Contains(permission);
        }

        /// <summary>Filter an arbitrary set of permission strings down to known permissions.</summary>
        public static List<string> Normalize(IEnumerable<string>? permissions)
        {
            if (permissions == null) return new List<string>();

            var list = permissions
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim())
                .Where(IsValid)
                .Distinct()
                .ToList();

            // The wildcard already grants everything; keeping individual keys next to it
            // makes role editors show a misleading count, so collapse to just "*".
            return list.Contains(FullAccess) ? new List<string> { FullAccess } : list;
        }
    }
}
