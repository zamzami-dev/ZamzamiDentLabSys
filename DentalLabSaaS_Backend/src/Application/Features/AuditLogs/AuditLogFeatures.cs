using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.Features.Cases.Queries;
using Domain.Enums;
using Domain.Interfaces.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.AuditLogs
{
    public class AuditLogDto
    {
        public long LogID { get; set; }
        public int LabID { get; set; }
        public string TableName { get; set; } = string.Empty;
        public int RecordID { get; set; }
        public string Action { get; set; } = string.Empty;
        public int? ChangedByUserID { get; set; }
        public string? ChangedByUserName { get; set; }
        public DateTime ChangedAt { get; set; }
        public string? OldValues { get; set; }
        public string? NewValues { get; set; }
    }

    /// <summary>
    /// Server-side, tenant-scoped search over an append-only audit trail.
    /// Page size is capped to protect both SQL Server and the API consumer.
    /// </summary>
    public record GetAuditLogsQuery : IRequest<PaginatedList<AuditLogDto>>
    {
        public int Page { get; init; } = 1;
        public int PageSize { get; init; } = 25;
        public string? TableName { get; init; }
        public AuditAction? Action { get; init; }
        public int? ChangedByUserID { get; init; }
        public int? RecordID { get; init; }
        public string? Search { get; init; }
        public DateTime? From { get; init; }
        public DateTime? To { get; init; }
    }

    public class GetAuditLogsQueryHandler : IRequestHandler<GetAuditLogsQuery, PaginatedList<AuditLogDto>>
    {
        private const int MaxPageSize = 100;

        private readonly IApplicationDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public GetAuditLogsQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<PaginatedList<AuditLogDto>> Handle(
            GetAuditLogsQuery request,
            CancellationToken cancellationToken)
        {
            var labID = GetCurrentLabID();

            if (request.From.HasValue && request.To.HasValue && request.From.Value > request.To.Value)
            {
                throw new ValidationException(new[] { "The 'from' date cannot be after the 'to' date." });
            }

            var page = Math.Max(1, request.Page);
            var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);
            var skip = (int)Math.Min(int.MaxValue, ((long)page - 1) * pageSize);

            // AuditLogs has no navigation properties to User. Keep reads
            // no-tracking; actor names are resolved separately for this page.
            var query = _context.AuditLogs
                .AsNoTracking()
                .Where(log => log.LabID == labID);

            if (!string.IsNullOrWhiteSpace(request.TableName))
            {
                var tableName = request.TableName.Trim();
                query = query.Where(log => log.TableName == tableName);
            }

            if (request.Action.HasValue)
            {
                var action = request.Action.Value;
                query = query.Where(log => log.Action == action);
            }

            if (request.ChangedByUserID.HasValue)
            {
                var changedByUserID = request.ChangedByUserID.Value;
                query = query.Where(log => log.ChangedByUserID == changedByUserID);
            }

            if (request.RecordID.HasValue)
            {
                var recordID = request.RecordID.Value;
                query = query.Where(log => log.RecordID == recordID);
            }

            if (request.From.HasValue)
            {
                var from = request.From.Value;
                query = query.Where(log => log.ChangedAt >= from);
            }

            if (request.To.HasValue)
            {
                var to = request.To.Value;
                query = query.Where(log => log.ChangedAt <= to);
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim();
                query = query.Where(log =>
                    log.TableName.Contains(term) ||
                    (log.OldValues != null && log.OldValues.Contains(term)) ||
                    (log.NewValues != null && log.NewValues.Contains(term)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var logs = await query
                .OrderByDescending(log => log.ChangedAt)
                .ThenByDescending(log => log.LogID)
                .Skip(skip)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var changedByUserIDs = logs
                .Where(log => log.ChangedByUserID.HasValue)
                .Select(log => log.ChangedByUserID!.Value)
                .Distinct()
                .ToList();

            var userNames = changedByUserIDs.Count == 0
                ? new Dictionary<int, string>()
                : await _context.Users
                    .AsNoTracking()
                    .Where(user => changedByUserIDs.Contains(user.Id))
                    .Select(user => new
                    {
                        user.Id,
                        user.FullName,
                        user.UserName
                    })
                    .ToDictionaryAsync(
                        user => user.Id,
                        user => DisplayName(user.FullName, user.UserName),
                        cancellationToken);

            var items = logs
                .Select(log => ToDto(
                    log,
                    log.ChangedByUserID.HasValue && userNames.TryGetValue(log.ChangedByUserID.Value, out var name)
                        ? name
                        : null))
                .ToList();

            return new PaginatedList<AuditLogDto>(items, totalCount, page, pageSize);
        }

        private int GetCurrentLabID()
        {
            var labID = _currentUser.LabId ?? 0;
            if (!_currentUser.IsAuthenticated || labID <= 0)
            {
                throw new ForbiddenAccessException();
            }

            return labID;
        }

        private static string DisplayName(string? fullName, string? userName)
        {
            if (!string.IsNullOrWhiteSpace(fullName)) return fullName.Trim();
            if (!string.IsNullOrWhiteSpace(userName)) return userName.Trim();
            return string.Empty;
        }

        private static AuditLogDto ToDto(Domain.Entities.AuditLog log, string? changedByUserName)
        {
            return new AuditLogDto
            {
                LogID = log.LogID,
                LabID = log.LabID,
                TableName = log.TableName,
                RecordID = log.RecordID,
                Action = log.Action.ToString(),
                ChangedByUserID = log.ChangedByUserID,
                ChangedByUserName = string.IsNullOrWhiteSpace(changedByUserName) ? null : changedByUserName,
                ChangedAt = AsUtc(log.ChangedAt),
                OldValues = log.OldValues,
                NewValues = log.NewValues
            };
        }

        private static DateTime AsUtc(DateTime value)
        {
            return value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
            };
        }
    }

    public record GetAuditLogDetailQuery(long LogID) : IRequest<AuditLogDto?>;

    public class GetAuditLogDetailQueryHandler : IRequestHandler<GetAuditLogDetailQuery, AuditLogDto?>
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public GetAuditLogDetailQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<AuditLogDto?> Handle(GetAuditLogDetailQuery request, CancellationToken cancellationToken)
        {
            var labID = _currentUser.LabId ?? 0;
            if (!_currentUser.IsAuthenticated || labID <= 0)
            {
                throw new ForbiddenAccessException();
            }

            var log = await _context.AuditLogs
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.LogID == request.LogID && item.LabID == labID,
                    cancellationToken);

            if (log == null) return null;

            string? changedByUserName = null;
            if (log.ChangedByUserID.HasValue)
            {
                var changedByUserID = log.ChangedByUserID.Value;
                var user = await _context.Users
                    .AsNoTracking()
                    .Where(user => user.Id == changedByUserID)
                    .Select(user => new { user.FullName, user.UserName })
                    .FirstOrDefaultAsync(cancellationToken);

                if (user != null)
                {
                    changedByUserName = !string.IsNullOrWhiteSpace(user.FullName)
                        ? user.FullName.Trim()
                        : user.UserName?.Trim();
                    if (string.IsNullOrWhiteSpace(changedByUserName)) changedByUserName = null;
                }
            }

            return new AuditLogDto
            {
                LogID = log.LogID,
                LabID = log.LabID,
                TableName = log.TableName,
                RecordID = log.RecordID,
                Action = log.Action.ToString(),
                ChangedByUserID = log.ChangedByUserID,
                ChangedByUserName = changedByUserName,
                ChangedAt = AsUtc(log.ChangedAt),
                OldValues = log.OldValues,
                NewValues = log.NewValues
            };
        }

        private static DateTime AsUtc(DateTime value)
        {
            return value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
            };
        }
    }
}
