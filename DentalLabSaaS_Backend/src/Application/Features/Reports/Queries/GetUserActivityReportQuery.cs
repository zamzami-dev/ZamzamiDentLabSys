using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reports.Queries
{
    /// <summary>
    /// User activity and login overview: who is active, dormant or never signed
    /// in, how many audit events and sessions each user produced in the period.
    /// </summary>
    public record GetUserActivityReportQuery(int LabID, DateTime From, DateTime To)
        : IRequest<UserActivityReportDto>;

    public class GetUserActivityReportQueryHandler
        : IRequestHandler<GetUserActivityReportQuery, UserActivityReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;

        public GetUserActivityReportQueryHandler(IUnitOfWork unitOfWork, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
        }

        public async Task<UserActivityReportDto> Handle(
            GetUserActivityReportQuery request,
            CancellationToken cancellationToken)
        {
            var from = request.From.Date;
            var to = request.To.Date.AddDays(1);
            var now = _dateTime.Now;
            var dormantThreshold = now.AddDays(-30);

            var users = await _unitOfWork.Repository<User>().Query()
                .Where(u => u.LabID == request.LabID && !u.IsDeleted)
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.UserName,
                    u.RoleId,
                    u.IsActive,
                    u.LastLogin
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var roles = await _unitOfWork.Repository<Role>().Query()
                .Where(r => !r.IsDeleted)
                .Select(r => new { r.Id, r.Name })
                .AsNoTracking()
                .ToListAsync(cancellationToken);
            var roleNames = roles.ToDictionary(r => r.Id, r => r.Name ?? $"#{r.Id}");

            var audit = await _unitOfWork.Repository<AuditLog>().Query()
                .Where(l => l.LabID == request.LabID &&
                            l.ChangedAt >= from && l.ChangedAt < to &&
                            l.ChangedByUserID != null)
                .Select(l => new { l.ChangedByUserID, l.ChangedAt })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var auditByUser = audit
                .GroupBy(l => l.ChangedByUserID!.Value)
                .ToDictionary(g => g.Key, g => new
                {
                    Count = g.Count(),
                    Last = (DateTime?)g.Max(x => x.ChangedAt)
                });

            var sessions = await _unitOfWork.Repository<RefreshToken>().Query()
                .Where(t => t.LabID == request.LabID &&
                            t.CreatedAt >= from && t.CreatedAt < to)
                .GroupBy(t => t.UserID)
                .Select(g => new { UserID = g.Key, Count = g.Count() })
                .AsNoTracking()
                .ToListAsync(cancellationToken);
            var sessionsByUser = sessions.ToDictionary(s => s.UserID, s => s.Count);

            var rows = users
                .Select(u =>
                {
                    auditByUser.TryGetValue(u.Id, out var activity);
                    var events = activity?.Count ?? 0;
                    var lastActivity = activity?.Last;
                    var daysSinceLogin = u.LastLogin.HasValue
                        ? (int?)Math.Max(0, (now.Date - u.LastLogin.Value.Date).Days)
                        : null;

                    var status = !u.IsActive ? "Disabled"
                        : !u.LastLogin.HasValue ? "Never"
                        : u.LastLogin.Value.Date < dormantThreshold.Date ? "Dormant"
                        : "Active";

                    return new UserActivityRowDto
                    {
                        UserID = u.Id,
                        FullName = string.IsNullOrWhiteSpace(u.FullName) ? u.UserName ?? $"#{u.Id}" : u.FullName,
                        UserName = u.UserName ?? string.Empty,
                        RoleName = roleNames.TryGetValue(u.RoleId, out var role) ? role : "—",
                        IsActive = u.IsActive,
                        LastLogin = u.LastLogin,
                        LastActivityAt = lastActivity,
                        AuditEvents = events,
                        Sessions = sessionsByUser.TryGetValue(u.Id, out var sessionCount) ? sessionCount : 0,
                        DaysSinceLogin = daysSinceLogin,
                        Status = status
                    };
                })
                .OrderBy(r => StatusOrder(r.Status))
                .ThenByDescending(r => r.LastActivityAt ?? r.LastLogin ?? DateTime.MinValue)
                .ThenBy(r => r.FullName)
                .ToList();

            var roleRows = users
                .GroupBy(u => u.RoleId)
                .Select(g =>
                {
                    var ids = g.Select(u => u.Id).ToHashSet();
                    return new UserActivityRoleRowDto
                    {
                        RoleID = g.Key,
                        RoleName = roleNames.TryGetValue(g.Key, out var role) ? role : $"#{g.Key}",
                        Users = g.Count(),
                        ActiveUsers = g.Count(u => u.IsActive),
                        AuditEvents = auditByUser
                            .Where(kv => ids.Contains(kv.Key))
                            .Sum(kv => kv.Value.Count)
                    };
                })
                .OrderByDescending(r => r.Users)
                .ToList();

            var trend = audit
                .GroupBy(l => l.ChangedAt.ToString("yyyy-MM-dd"))
                .OrderBy(g => g.Key)
                .Select(g => new UserActivityTrendDto
                {
                    Period = g.Key,
                    AuditEvents = g.Count(),
                    ActiveUsers = g.Select(x => x.ChangedByUserID!.Value).Distinct().Count()
                })
                .ToList();

            var loggedInInPeriod = users.Count(u =>
                u.LastLogin.HasValue &&
                u.LastLogin.Value >= from && u.LastLogin.Value < to);

            return new UserActivityReportDto
            {
                From = from,
                To = to.AddDays(-1),
                Kpis = new UserActivityKpisDto
                {
                    TotalUsers = users.Count,
                    ActiveUsers = users.Count(u => u.IsActive),
                    InactiveUsers = users.Count(u => !u.IsActive),
                    NeverLoggedIn = users.Count(u => !u.LastLogin.HasValue),
                    LoggedInInPeriod = loggedInInPeriod,
                    UsersWithActivity = auditByUser.Count,
                    DormantUsers = users.Count(u =>
                        u.LastLogin.HasValue && u.LastLogin.Value.Date < dormantThreshold.Date),
                    AuditEvents = audit.Count
                },
                Roles = roleRows,
                Trend = trend,
                Rows = rows
            };
        }

        private static int StatusOrder(string status) => status switch
        {
            "Active" => 1,
            "Dormant" => 2,
            "Never" => 3,
            _ => 4
        };
    }
}
