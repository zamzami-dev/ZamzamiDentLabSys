using Application.Common.Exceptions;
using Application.DTOs;
using Application.Features.Cases.Queries;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.CaseRequests
{
    public record GetCaseRequestsListQuery(
        CaseRequestStatus? Status = null,
        string? SearchTerm = null,
        int Page = 1,
        int PageSize = 20) : IRequest<PaginatedList<CaseRequestListDto>>;

    public class GetCaseRequestsListQueryHandler
        : IRequestHandler<GetCaseRequestsListQuery, PaginatedList<CaseRequestListDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetCaseRequestsListQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<PaginatedList<CaseRequestListDto>> Handle(
            GetCaseRequestsListQuery request,
            CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var page = request.Page < 1 ? 1 : request.Page;
            var pageSize = request.PageSize is < 1 or > 200 ? 20 : request.PageSize;

            var requests = CaseRequestAccess
                .ApplyScope(await _unitOfWork.CaseRequests.GetByLabAsync(labId, request.Status), _currentUser)
                .ToList();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim();
                requests = requests.Where(r =>
                    Contains(r.RequestNumber, term)
                    || Contains(CaseRequestMapping.PatientName(r), term)
                    || Contains(CaseRequestMapping.DentistName(r), term)
                    || Contains(r.Clinic?.ClinicName, term)
                    || r.Items.Any(i => Contains(i.Product?.ProductName, term)))
                    .ToList();
            }

            var totalCount = requests.Count;
            var items = requests
                .OrderByDescending(r => r.SubmittedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(CaseRequestMapping.ToListDto)
                .ToList();

            return new PaginatedList<CaseRequestListDto>(items, totalCount, page, pageSize);
        }

        private static bool Contains(string? value, string term) =>
            !string.IsNullOrEmpty(value) && value.Contains(term, StringComparison.OrdinalIgnoreCase);
    }

    public record GetCaseRequestByIdQuery(int CaseRequestID) : IRequest<CaseRequestDto>;

    public class GetCaseRequestByIdQueryHandler : IRequestHandler<GetCaseRequestByIdQuery, CaseRequestDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetCaseRequestByIdQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<CaseRequestDto> Handle(GetCaseRequestByIdQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var entity = await _unitOfWork.CaseRequests.GetWithDetailsAsync(request.CaseRequestID);
            if (entity == null || entity.LabID != labId || entity.IsDeleted)
                throw new NotFoundException("CaseRequest", request.CaseRequestID);

            CaseRequestAccess.EnsureCanAccess(_currentUser, entity);
            return CaseRequestMapping.ToDto(entity);
        }
    }
}
