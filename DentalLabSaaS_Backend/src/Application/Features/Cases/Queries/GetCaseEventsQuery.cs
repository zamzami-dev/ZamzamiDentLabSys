using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Cases.Queries
{
    /// <summary>
    /// Read-only timeline for a case, newest first.
    /// </summary>
    public record GetCaseEventsQuery(int CaseID) : IRequest<List<CaseEventDto>>;

    public class GetCaseEventsQueryHandler : IRequestHandler<GetCaseEventsQuery, List<CaseEventDto>>
    {
        private readonly ICaseRepository _caseRepository;
        private readonly ICurrentUserService _currentUser;

        public GetCaseEventsQueryHandler(
            ICaseRepository caseRepository,
            ICurrentUserService currentUser)
        {
            _caseRepository = caseRepository;
            _currentUser = currentUser;
        }

        public async Task<List<CaseEventDto>> Handle(GetCaseEventsQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var caseEntity = await _caseRepository.GetWithDetailsAsync(request.CaseID);
            if (caseEntity == null || caseEntity.IsDeleted || caseEntity.LabID != labId)
                throw new NotFoundException(nameof(Case), request.CaseID);

            EnsureCanAccess(caseEntity);

            return caseEntity.CaseEvents
                .OrderByDescending(e => e.PerformedAt)
                .ThenByDescending(e => e.EventID)
                .Select(e => new CaseEventDto
                {
                    EventID = e.EventID,
                    CaseID = e.CaseID,
                    CaseStepID = e.CaseStepID,
                    StageName = e.CaseStep?.StageType?.StageName,
                    StageNameAr = e.CaseStep?.StageType?.StageNameAr,
                    CaseTrialID = e.CaseTrialID,
                    ReworkID = e.ReworkID,
                    EventType = e.EventType.ToString(),
                    FromStatus = e.FromStatus,
                    ToStatus = e.ToStatus,
                    PerformedByUserID = e.PerformedByUserID,
                    PerformedByUserName = e.PerformedByUser?.FullName,
                    PerformedAt = e.PerformedAt,
                    Remarks = e.Remarks
                })
                .ToList();
        }

        private void EnsureCanAccess(Case caseEntity)
        {
            var clinicId = Application.Common.Security.PortalScope.ClinicId(_currentUser);
            if (Application.Common.Security.PortalScope.IsClinicPortal(_currentUser))
            {
                if (!clinicId.HasValue || caseEntity.ClinicID != clinicId.Value)
                    throw new ForbiddenAccessException();
                return;
            }

            var dentistId = Application.Common.Security.PortalScope.DentistId(_currentUser);
            if (Application.Common.Security.PortalScope.IsDentistPortal(_currentUser))
            {
                if (!dentistId.HasValue || caseEntity.DentistID != dentistId.Value)
                    throw new ForbiddenAccessException();
                return;
            }

            if (Application.Common.Security.PortalScope.IsTechnicianScope(_currentUser))
            {
                var technicianId = Application.Common.Security.PortalScope.TechnicianId(_currentUser);
                if (technicianId.HasValue &&
                    !caseEntity.CaseSteps.Any(s => s.TechnicianID == technicianId.Value))
                    throw new ForbiddenAccessException();
            }
        }
    }
}
