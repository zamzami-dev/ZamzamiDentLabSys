using Domain.Interfaces.Services;
using System;

namespace Application.Common.Security
{
    /// <summary>
    /// Single place that resolves the row-level scope of the current user for
    /// clinic and dentist portal accounts.
    ///
    /// Portal users are always treated as scoped, even when the user row is
    /// missing the <c>LinkedEntityID</c>/<c>LinkedEntityType</c> link (for example
    /// accounts created before portal linking was introduced). In that case the
    /// resolved id is <c>null</c> and callers must fail closed — returning an empty
    /// result — so a misconfigured account can never read another clinic's or
    /// dentist's records.
    /// </summary>
    public static class PortalScope
    {
        public const string ClinicType = "Clinic";
        public const string DentistType = "Dentist";
        public const string TechnicianType = "Technician";

        private const string ClinicPortalRole = "ClinicPortal";
        private const string DentistPortalRole = "DentistPortal";

        public static bool IsClinicPortal(ICurrentUserService user)
        {
            var role = user.RoleName;
            if (!string.IsNullOrWhiteSpace(role))
            {
                if (Equals(role, ClinicPortalRole)) return true;
                if (Equals(role, DentistPortalRole)) return false;
            }

            return Equals(user.LinkedEntityType, ClinicType);
        }

        public static bool IsDentistPortal(ICurrentUserService user)
        {
            var role = user.RoleName;
            if (!string.IsNullOrWhiteSpace(role))
            {
                if (Equals(role, DentistPortalRole)) return true;
                if (Equals(role, ClinicPortalRole)) return false;
            }

            return Equals(user.LinkedEntityType, DentistType);
        }

        /// <summary>Technicians are scoped to the cases that hold one of their steps.</summary>
        public static bool IsTechnicianScope(ICurrentUserService user) =>
            Equals(user.LinkedEntityType, TechnicianType);

        /// <summary>
        /// Clinic id for clinic-portal users, or <c>null</c> when the link is missing
        /// or points at a different entity type (a conflicting link is never trusted).
        /// </summary>
        public static int? ClinicId(ICurrentUserService user) =>
            IsClinicPortal(user) && LinkMatches(user, ClinicType) ? user.LinkedEntityId : null;

        /// <summary>
        /// Dentist id for dentist-portal users, or <c>null</c> when the link is missing
        /// or points at a different entity type.
        /// </summary>
        public static int? DentistId(ICurrentUserService user) =>
            IsDentistPortal(user) && LinkMatches(user, DentistType) ? user.LinkedEntityId : null;

        /// <summary>Technician id for technician users, or <c>null</c> when the link is missing.</summary>
        public static int? TechnicianId(ICurrentUserService user) =>
            IsTechnicianScope(user) ? user.LinkedEntityId : null;

        /// <summary>
        /// A link with no type is tolerated (older rows only stored the id); a link that
        /// declares a different type is treated as unusable and fails closed.
        /// </summary>
        private static bool LinkMatches(ICurrentUserService user, string expectedType) =>
            string.IsNullOrWhiteSpace(user.LinkedEntityType) ||
            Equals(user.LinkedEntityType, expectedType);

        private static bool Equals(string? value, string expected) =>
            string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);
    }
}
