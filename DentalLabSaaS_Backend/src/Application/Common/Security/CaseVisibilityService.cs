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
            var clinicId = PortalScope.ClinicId(_currentUser);
            if (PortalScope.IsClinicPortal(_currentUser))
                return clinicId.HasValue
                    ? cases.Where(c => c.ClinicID == clinicId.Value)
                    : cases.Where(_ => false);

            var dentistId = PortalScope.DentistId(_currentUser);
            if (PortalScope.IsDentistPortal(_currentUser))
                return dentistId.HasValue
                    ? cases.Where(c => c.DentistID == dentistId.Value)
                    : cases.Where(_ => false);

            if (PortalScope.IsTechnicianScope(_currentUser))
            {
                var technicianId = PortalScope.TechnicianId(_currentUser);
                return technicianId.HasValue
                    ? cases.Where(c => c.CaseSteps.Any(s => s.TechnicianID == technicianId.Value))
                    : cases;
            }

            return cases;
        }

        public IEnumerable<Case> Apply(IEnumerable<Case> cases)
        {
            var clinicId = PortalScope.ClinicId(_currentUser);
            if (PortalScope.IsClinicPortal(_currentUser))
                return clinicId.HasValue
                    ? cases.Where(c => c.ClinicID == clinicId.Value)
                    : Enumerable.Empty<Case>();

            var dentistId = PortalScope.DentistId(_currentUser);
            if (PortalScope.IsDentistPortal(_currentUser))
                return dentistId.HasValue
                    ? cases.Where(c => c.DentistID == dentistId.Value)
                    : Enumerable.Empty<Case>();

            if (PortalScope.IsTechnicianScope(_currentUser))
            {
                var technicianId = PortalScope.TechnicianId(_currentUser);
                return technicianId.HasValue
                    ? cases.Where(c => c.CaseSteps.Any(s => s.TechnicianID == technicianId.Value))
                    : cases;
            }

            return cases;
        }
    }
}
