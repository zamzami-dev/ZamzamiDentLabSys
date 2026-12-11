using System;
using System.Collections.Generic;
using System.Linq;

namespace Application.Common.Security
{
    /// <summary>
    /// Default permission grants for the built-in roles. This is the single source of
    /// truth shared by the development seeder (<c>DemoDataSeeder.EnsureRolePermissionsAsync</c>)
    /// and the data migration that patches existing databases
    /// (<c>Infrastructure.Migrations.SyncBuiltInRolePermissions</c>).
    /// </summary>
    public static class RolePermissionDefaults
    {
        public static IReadOnlyDictionary<string, IReadOnlyList<string>> All { get; } = Build();

        /// <summary>Returns the default permissions of a role, or an empty list when the role is custom.</summary>
        public static IReadOnlyList<string> For(string? roleName) =>
            roleName != null && All.TryGetValue(roleName, out var permissions)
                ? permissions
                : Array.Empty<string>();

        private static IReadOnlyDictionary<string, IReadOnlyList<string>> Build()
        {
            var allPermissions = PermissionCatalog.AllKeys.ToArray();

            return new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["SysAdmin"] = new[] { PermissionCatalog.FullAccess },
                ["LabAdmin"] = allPermissions,
                ["Receptionist"] = new[]
                {
                    // Case entry, clinic communication and intake — deliberately no pricing,
                    // invoicing, payments or financial reports (see role matrix).
                    "dashboard.view", "cases.view", "cases.create", "cases.update",
                    "requests.view", "requests.create", "requests.update", "requests.review",
                    "clinics.view", "dentists.view", "patients.view", "patients.create", "patients.update",
                    "caseTypes.view", "workStages.view", "products.view", "delivery.update",
                    "trial.send",
                    "notifications.view", "notifications.update"
                },
                ["Technician"] = new[]
                {
                    "dashboard.view", "cases.view", "cases.update", "cases.steps", "rework.request",
                    "materials.view", "inventory.view", "workStages.view",
                    "caseTypes.view", "notifications.view", "notifications.update"
                },
                ["QualityControl"] = new[]
                {
                    "dashboard.view", "cases.view", "cases.update", "cases.steps", "cases.return", "qc.approve",
                    "rework.view", "rework.request", "rework.approve",
                    "workStages.view", "caseTypes.view",
                    "notifications.view", "notifications.update"
                },
                ["Accountant"] = new[]
                {
                    "dashboard.view", "cases.view",
                    "clinics.view", "dentists.view", "patients.view",
                    // Needed to price invoices and review technician commissions.
                    "pricing.view", "technicians.view", "workStages.view",
                    "invoices.view", "invoices.create", "invoices.update", "invoices.delete",
                    "payments.view", "payments.create",
                    "cash.view", "cash.create", "cash.update",
                    "vouchers.view", "vouchers.create", "vouchers.update", "vouchers.delete", "vouchers.post",
                    "expenses.view", "expenses.create", "expenses.update", "expenses.delete",
                    "salaries.view", "salaries.pay",
                    "custody.view", "custody.create", "custody.update", "custody.settle",
                    "purchases.view", "materials.view", "inventory.view",
                    "balances.view", "reports.view", "reports.financial",
                    "notifications.view", "notifications.update"
                },
                ["Storekeeper"] = new[]
                {
                    "dashboard.view",
                    "materials.view", "materials.create", "materials.update", "materials.delete",
                    "inventory.view", "inventory.update",
                    "suppliers.view", "suppliers.create", "suppliers.update", "suppliers.delete",
                    "purchases.view", "purchases.create", "purchases.update", "purchases.delete",
                    "purchases.receive", "purchases.pay",
                    "products.view", "units.view", "workStages.view",
                    "notifications.view", "notifications.update"
                },
                ["DeliveryDriver"] = new[]
                {
                    "dashboard.view", "cases.view", "delivery.update", "trial.send",
                    "notifications.view", "notifications.update"
                },
                ["ClinicPortal"] = new[]
                {
                    "dashboard.view", "cases.view", "invoices.view", "payments.view",
                    "requests.view", "requests.create", "requests.update",
                    "trial.view",
                    "clinics.view", "dentists.view", "patients.view", "products.view"
                },
                ["DentistPortal"] = new[]
                {
                    "dashboard.view", "cases.view",
                    "requests.view", "requests.create", "requests.update",
                    "trial.view", "trial.approve",
                    "clinics.view", "dentists.view", "patients.view", "products.view"
                }
            };
        }
    }
}
