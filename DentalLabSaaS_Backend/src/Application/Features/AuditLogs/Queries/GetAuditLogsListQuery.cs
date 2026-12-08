using Application.Common.Exceptions;
using Application.DTOs;
using Application.Features.Cases.Queries;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.AuditLogs.Queries
{
    public record GetAuditLogsListQuery(
        int Page = 1,
        int PageSize = 25,
        string? SearchTerm = null,
        string? TableName = null) : IRequest<PaginatedList<AuditLogDto>>;

    public class GetAuditLogsListQueryHandler
        : IRequestHandler<GetAuditLogsListQuery, PaginatedList<AuditLogDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetAuditLogsListQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<PaginatedList<AuditLogDto>> Handle(
            GetAuditLogsListQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();

            var logs = await _unitOfWork.Repository<AuditLog>().FindAsync(l => l.LabID == labId);
            var query = logs.AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.TableName))
                query = query.Where(l => l.TableName == request.TableName);

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim();
                query = query.Where(l =>
                    l.TableName.Contains(term) ||
                    (l.NewValues != null && l.NewValues.Contains(term)) ||
                    (l.OldValues != null && l.OldValues.Contains(term)));
            }

            var totalCount = query.Count();
            var page = Math.Max(request.Page, 1);
            var pageSize = Math.Clamp(request.PageSize, 1, 200);

            var rows = query
                .OrderByDescending(l => l.ChangedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var userIds = rows
                .Where(l => l.ChangedByUserID.HasValue)
                .Select(l => l.ChangedByUserID!.Value)
                .Distinct()
                .ToList();

            var userNames = (await _unitOfWork.Repository<User>()
                    .FindAsync(u => userIds.Contains(u.Id) && u.LabID == labId))
                .ToDictionary(u => u.Id, u => u.FullName);

            var items = rows.Select(l => new AuditLogDto
            {
                LogID = l.LogID,
                TableName = l.TableName,
                RecordID = l.RecordID,
                Action = l.Action.ToString(),
                ChangedByUserID = l.ChangedByUserID,
                ChangedByUserName = l.ChangedByUserID.HasValue &&
                                    userNames.TryGetValue(l.ChangedByUserID.Value, out var name)
                    ? name
                    : null,
                ChangedAt = l.ChangedAt,
                OldValues = l.OldValues,
                NewValues = l.NewValues
            }).ToList();

            return new PaginatedList<AuditLogDto>(items, totalCount, page, pageSize);
        }
    }
}
