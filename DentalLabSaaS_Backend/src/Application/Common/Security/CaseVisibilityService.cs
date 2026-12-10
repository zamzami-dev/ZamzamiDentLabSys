using Domain.Entities;
using Domain.Interfaces.Services;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Application.Common.Security
{
    /// <summary>
    /// Applies row-level visibility for portal users. Lab staff (no linked entity)
    /// see every case in the lab; technicians see cases they have a step on, and
    /// clinic/dentist portal users see only their own cases.
    /// </summary>
    public interface ICaseVisibilityService
    {
        IQueryable<Case> Apply(IQueryable<Case> cases);
        IEnumerable<Case> Apply(IEnumerable<Case> cases);
    }

    public class CaseVisibilityService : ICaseVisibilityService
    {
        private readonly ICurrentUserService _currentUser;

        public CaseVisibilityService(ICurrentUserService currentUser)
        {
            _currentUser = currentUser;
        }

        public IQueryable<Case> Apply(IQueryable<Case> cases)
        {
            var linkedId = _currentUser.LinkedEntityId;
            if (!linkedId.HasValue) return cases;

            var linkedType = _currentUser.LinkedEntityType;

            if (string.Equals(linkedType, "Technician", StringComparison.OrdinalIgnoreCase))
                return cases.Where(c => c.CaseSteps.Any(s => s.TechnicianID == linkedId.Value));

            if (string.Equals(linkedType, "Clinic", StringComparison.OrdinalIgnoreCase))
                return cases.Where(c => c.ClinicID == linkedId.Value);

            if (string.Equals(linkedType, "Dentist", StringComparison.OrdinalIgnoreCase))
                return cases.Where(c => c.DentistID == linkedId.Value);

            return cases;
        }

        public IEnumerable<Case> Apply(IEnumerable<Case> cases)
        {
            var linkedId = _currentUser.LinkedEntityId;
            if (!linkedId.HasValue) return cases;

            var linkedType = _currentUser.LinkedEntityType;

            if (string.Equals(linkedType, "Technician", StringComparison.OrdinalIgnoreCase))
                return cases.Where(c => c.CaseSteps.Any(s => s.TechnicianID == linkedId.Value));

            if (string.Equals(linkedType, "Clinic", StringComparison.OrdinalIgnoreCase))
                return cases.Where(c => c.ClinicID == linkedId.Value);

            if (string.Equals(linkedType, "Dentist", StringComparison.OrdinalIgnoreCase))
                return cases.Where(c => c.DentistID == linkedId.Value);

            return cases;
        }
    }
}
