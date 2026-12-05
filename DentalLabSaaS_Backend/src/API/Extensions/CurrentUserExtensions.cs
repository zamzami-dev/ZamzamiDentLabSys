using Domain.Interfaces.Services;

namespace API.Extensions
{
    /// <summary>
    /// Tenant helpers shared by controllers. The lab id always comes from the
    /// authenticated user; a caller may echo it back but can never switch labs.
    /// </summary>
    public static class CurrentUserExtensions
    {
        /// <summary>
        /// Resolves the effective lab id. Returns <c>null</c> when the user is not
        /// attached to a lab or tries to access a different lab.
        /// </summary>
        public static int? ResolveLabId(this ICurrentUserService currentUser, int? requestedLabId)
        {
            var current = currentUser.LabId;
            if (!current.HasValue || current.Value <= 0) return null;
            if (requestedLabId.HasValue && requestedLabId.Value > 0 &&
                requestedLabId.Value != current.Value)
                return null;
            return current;
        }

        public static bool TryResolveLabId(
            this ICurrentUserService currentUser, int? requestedLabId, out int labId)
        {
            var resolved = currentUser.ResolveLabId(requestedLabId);
            labId = resolved ?? 0;
            return resolved.HasValue;
        }

        /// <summary>
        /// Resolves the lab id for a create/update body. A non-zero body lab id has
        /// to match the authenticated user's lab; zero means "use my lab".
        /// </summary>
        public static bool TryApplyLabId(
            this ICurrentUserService currentUser, int bodyLabId, out int labId)
        {
            var current = currentUser.LabId;
            if (!current.HasValue || current.Value <= 0)
            {
                labId = 0;
                return false;
            }

            if (bodyLabId != 0 && bodyLabId != current.Value)
            {
                labId = 0;
                return false;
            }

            labId = current.Value;
            return true;
        }
    }
}
