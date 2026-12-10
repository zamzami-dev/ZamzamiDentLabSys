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
    /// Notification delivery health: read/unread balance, stale unread items,
    /// per-rule configuration gaps (inactive or missing targets) and volume trend.
    /// </summary>
    public record GetNotificationHealthReportQuery(int LabID)
        : IRequest<NotificationHealthReportDto>;

    public class GetNotificationHealthReportQueryHandler
        : IRequestHandler<GetNotificationHealthReportQuery, NotificationHealthReportDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;

        public GetNotificationHealthReportQueryHandler(IUnitOfWork unitOfWork, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
        }

        public async Task<NotificationHealthReportDto> Handle(
            GetNotificationHealthReportQuery request,
            CancellationToken cancellationToken)
        {
            var now = _dateTime.Now;
            var staleBefore = now.AddDays(-7);
            var last30 = now.AddDays(-30);

            var notifications = await _unitOfWork.Repository<Notification>().Query()
                .Where(n => n.LabID == request.LabID)
                .Select(n => new
                {
                    n.NotificationID,
                    n.Type,
                    n.IsRead,
                    n.RuleID,
                    n.CreatedAt
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var rules = await _unitOfWork.Repository<NotificationRule>().Query()
                .Where(r => r.LabID == request.LabID)
                .Select(r => new
                {
                    r.NotificationRuleID,
                    r.Name,
                    r.Type,
                    r.IsActive,
                    r.IsCritical,
                    r.InAppEnabled,
                    r.EmailEnabled,
                    r.SmsEnabled,
                    r.WhatsAppEnabled,
                    TargetCount = r.Targets.Count()
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var byRule = notifications
                .Where(n => n.RuleID.HasValue)
                .GroupBy(n => n.RuleID!.Value)
                .ToDictionary(g => g.Key, g => new
                {
                    Count = g.Count(),
                    Unread = g.Count(x => !x.IsRead),
                    LastSentAt = (DateTime?)g.Max(x => x.CreatedAt)
                });

            var types = notifications
                .GroupBy(n => n.Type)
                .Select(g => new NotificationTypeRowDto
                {
                    Type = g.Key.ToString(),
                    Total = g.Count(),
                    Unread = g.Count(x => !x.IsRead),
                    Read = g.Count(x => x.IsRead),
                    LastSentAt = g.Max(x => (DateTime?)x.CreatedAt)
                })
                .OrderByDescending(t => t.Total)
                .ToList();

            var ruleRows = rules
                .Select(r =>
                {
                    byRule.TryGetValue(r.NotificationRuleID, out var stats);
                    var channels = new List<string>();
                    if (r.InAppEnabled) channels.Add("InApp");
                    if (r.EmailEnabled) channels.Add("Email");
                    if (r.SmsEnabled) channels.Add("SMS");
                    if (r.WhatsAppEnabled) channels.Add("WhatsApp");
                    return new NotificationRuleRowDto
                    {
                        RuleID = r.NotificationRuleID,
                        Name = string.IsNullOrWhiteSpace(r.Name) ? r.Type.ToString() : r.Name!,
                        Type = r.Type.ToString(),
                        IsActive = r.IsActive,
                        IsCritical = r.IsCritical,
                        Channels = channels.Count == 0 ? "—" : string.Join(", ", channels),
                        TargetCount = r.TargetCount,
                        NotificationCount = stats?.Count ?? 0,
                        UnreadCount = stats?.Unread ?? 0,
                        LastSentAt = stats?.LastSentAt
                    };
                })
                .OrderByDescending(r => r.IsActive)
                .ThenByDescending(r => r.NotificationCount)
                .ToList();

            var trend = notifications
                .GroupBy(n => WeekStart(n.CreatedAt))
                .OrderBy(g => g.Key)
                .Select(g => new NotificationHealthTrendDto
                {
                    Period = g.Key.ToString("yyyy-MM-dd"),
                    Sent = g.Count(),
                    Read = g.Count(x => x.IsRead)
                })
                .ToList();

            var unread = notifications.Count(n => !n.IsRead);

            return new NotificationHealthReportDto
            {
                GeneratedAt = now,
                Kpis = new NotificationHealthKpisDto
                {
                    TotalNotifications = notifications.Count,
                    Unread = unread,
                    Read = notifications.Count - unread,
                    UnreadRate = notifications.Count > 0
                        ? Math.Round((double)unread / notifications.Count * 100, 1)
                        : 0,
                    Last30Days = notifications.Count(n => n.CreatedAt >= last30),
                    StaleUnread = notifications.Count(n => !n.IsRead && n.CreatedAt < staleBefore),
                    ActiveRules = rules.Count(r => r.IsActive),
                    InactiveRules = rules.Count(r => !r.IsActive),
                    RulesWithoutTargets = rules.Count(r => r.TargetCount == 0)
                },
                Types = types,
                Rules = ruleRows,
                Trend = trend
            };
        }

        private static DateTime WeekStart(DateTime value)
        {
            var date = value.Date;
            var offset = ((int)date.DayOfWeek + 6) % 7; // Monday = 0
            return date.AddDays(-offset);
        }
    }
}
