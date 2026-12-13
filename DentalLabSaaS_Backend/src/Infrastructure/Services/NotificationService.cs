using Application.Common.Interfaces;
using Application.Common.Security;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.Services
{
    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _db;
        private readonly IDateTimeService _dateTime;
        private readonly INotificationRealtimePublisher _publisher;
        private readonly ILogger<NotificationService> _logger;

        /// <summary>
        /// الجمهور الافتراضي عند عدم وجود قواعد مخصصة للمختبر، بحسب الصلاحية.
        /// </summary>
        private static readonly Dictionary<NotificationType, string[]> DefaultAudiencePermissions = new()
        {
            [NotificationType.CaseReady] = new[] { "cases.view" },
            [NotificationType.CaseDue] = new[] { "cases.view" },
            [NotificationType.StockLow] = new[] { "inventory.view" },
            [NotificationType.PaymentReceived] = new[] { "invoices.view", "payments.view" },
            [NotificationType.InvoiceOverdue] = new[] { "invoices.view" },
            [NotificationType.ReworkRequest] = new[] { "cases.update" },
            [NotificationType.SystemAlert] = new[] { "notifications.view" },
            [NotificationType.CaseAssigned] = new[] { "cases.steps" },
            // A new portal request belongs to intake/administration, not to the
            // clinic or dentist who submitted it.
            [NotificationType.NewCaseRequest] = new[] { "requests.review" }
        };

        public NotificationService(
            ApplicationDbContext db,
            IDateTimeService dateTime,
            INotificationRealtimePublisher publisher,
            ILogger<NotificationService> logger)
        {
            _db = db;
            _dateTime = dateTime;
            _publisher = publisher;
            _logger = logger;
        }

        public Task SendNotificationAsync(
            int labId,
            int? userId,
            NotificationType type,
            string title,
            string body,
            string? relatedEntity = null,
            int? relatedId = null,
            string? templateKey = null,
            string? templateData = null,
            string? dedupeKey = null,
            IEnumerable<int>? additionalUserIds = null)
        {
            return DispatchAsync(new NotificationDispatch
            {
                LabID = labId,
                Type = type,
                Title = title,
                Body = body,
                RelatedEntity = relatedEntity,
                RelatedID = relatedId,
                TemplateKey = templateKey,
                TemplateData = templateData,
                DedupeKey = dedupeKey,
                DirectUserID = userId,
                AdditionalUserIDs = additionalUserIds?.Distinct().ToList() ?? new List<int>()
            });
        }

        public async Task DispatchAsync(NotificationDispatch dispatch)
        {
            var labUsers = await _db.Users.AsNoTracking()
                .Where(u => u.LabID == dispatch.LabID && u.IsActive && !u.IsDeleted)
                .Select(u => new { u.Id, u.RoleId })
                .ToListAsync();

            if (labUsers.Count == 0)
                return;

            var rolePermissions = await _db.RoleClaims.AsNoTracking()
                .Where(c => c.ClaimType == PermissionCatalog.ClaimType)
                .Select(c => new { c.RoleId, c.ClaimValue })
                .ToListAsync();

            HashSet<int> UsersWithPermission(string permission)
            {
                var roleIds = rolePermissions
                    .Where(c => c.ClaimValue == PermissionCatalog.FullAccess ||
                                c.ClaimValue == permission)
                    .Select(c => c.RoleId)
                    .ToHashSet();
                return labUsers.Where(u => roleIds.Contains(u.RoleId))
                    .Select(u => u.Id)
                    .ToHashSet();
            }

            var targetUserIds = new HashSet<int>();
            int? matchedRuleId = null;
            var critical = false;

            if (dispatch.DirectUserID.HasValue)
            {
                targetUserIds.Add(dispatch.DirectUserID.Value);
            }
            else
            {
                var rules = await _db.NotificationRules.AsNoTracking()
                    .Include(r => r.Targets)
                    .Where(r => r.LabID == dispatch.LabID && r.Type == dispatch.Type && r.IsActive)
                    .ToListAsync();

                var allUserIds = labUsers.Select(u => u.Id).ToHashSet();
                var activeRules = rules.Where(r => r.InAppEnabled).ToList();
                matchedRuleId = activeRules.FirstOrDefault()?.NotificationRuleID;
                // A critical rule lets its audience bypass a personal in-app mute.
                critical = activeRules.Any(r => r.IsCritical);

                if (rules.Count == 0)
                {
                    // No explicit rules: fall back to the permission-based default audience.
                    if (DefaultAudiencePermissions.TryGetValue(dispatch.Type, out var permissions))
                    {
                        foreach (var permission in permissions)
                            targetUserIds.UnionWith(UsersWithPermission(permission));
                    }

                    if (targetUserIds.Count == 0)
                        targetUserIds.UnionWith(allUserIds);
                }
                else
                {
                    foreach (var rule in activeRules)
                    {
                        foreach (var target in rule.Targets)
                        {
                            switch (target.TargetType)
                            {
                                case NotificationAudienceType.All:
                                    targetUserIds.UnionWith(allUserIds);
                                    break;
                                case NotificationAudienceType.Role when target.RoleID.HasValue:
                                    targetUserIds.UnionWith(
                                        labUsers.Where(u => u.RoleId == target.RoleID.Value).Select(u => u.Id));
                                    break;
                                case NotificationAudienceType.User when target.UserID.HasValue:
                                    if (allUserIds.Contains(target.UserID.Value))
                                        targetUserIds.Add(target.UserID.Value);
                                    break;
                                case NotificationAudienceType.Permission when !string.IsNullOrWhiteSpace(target.PermissionKey):
                                    targetUserIds.UnionWith(UsersWithPermission(target.PermissionKey!));
                                    break;
                            }
                        }
                    }
                }
            }

            targetUserIds.UnionWith(dispatch.AdditionalUserIDs);
            targetUserIds.IntersectWith(labUsers.Select(u => u.Id));
            if (targetUserIds.Count == 0)
                return;

            var preferences = await _db.NotificationPreferences.AsNoTracking()
                .Where(p => p.Type == dispatch.Type && targetUserIds.Contains(p.UserID))
                .ToDictionaryAsync(p => p.UserID);

            var alreadySent = new HashSet<int>();
            if (!string.IsNullOrWhiteSpace(dispatch.DedupeKey))
            {
                alreadySent = (await _db.Notifications.AsNoTracking()
                        .Where(n => n.LabID == dispatch.LabID &&
                                    n.DedupeKey == dispatch.DedupeKey &&
                                    n.UserID.HasValue)
                        .Select(n => n.UserID!.Value)
                        .ToListAsync())
                    .ToHashSet();
            }

            var created = new List<(int UserId, Notification Entity)>();
            var now = _dateTime.Now;

            foreach (var userId in targetUserIds)
            {
                if (!critical &&
                    preferences.TryGetValue(userId, out var preference) &&
                    !preference.InAppEnabled)
                    continue;

                if (alreadySent.Contains(userId))
                    continue;

                var entity = new Notification
                {
                    LabID = dispatch.LabID,
                    UserID = userId,
                    Type = dispatch.Type,
                    Title = dispatch.Title,
                    Body = dispatch.Body,
                    RelatedEntity = dispatch.RelatedEntity,
                    RelatedID = dispatch.RelatedID,
                    RuleID = matchedRuleId,
                    TemplateKey = dispatch.TemplateKey,
                    TemplateData = dispatch.TemplateData,
                    DedupeKey = dispatch.DedupeKey,
                    CreatedAt = now
                };

                await _db.Notifications.AddAsync(entity);
                created.Add((userId, entity));
            }

            if (created.Count == 0)
                return;

            await _db.SaveChangesAsync();

            foreach (var (userId, entity) in created)
            {
                try
                {
                    await _publisher.PublishAsync(userId, MapToDto(entity));
                }
                catch (Exception ex)
                {
                    // A realtime failure must never fail the business transaction.
                    _logger.LogWarning(ex, "Failed to publish notification {NotificationId} in realtime.", entity.NotificationID);
                }
            }
        }

        public async Task<bool> MarkAsReadAsync(int notificationId, int? labId = null, int? userId = null)
        {
            if (!labId.HasValue || !userId.HasValue)
                return false;

            var notification = await _db.Notifications
                .FirstOrDefaultAsync(n => n.NotificationID == notificationId);
            if (notification == null ||
                notification.LabID != labId.Value ||
                notification.UserID != userId.Value)
                return false;

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                await _db.SaveChangesAsync();
            }

            var unread = await _db.Notifications.CountAsync(n =>
                n.LabID == labId.Value && n.UserID == userId.Value && !n.IsRead);

            try
            {
                await _publisher.PublishReadAsync(userId.Value, notificationId, unread);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to publish read event for notification {NotificationId}.", notificationId);
            }

            return true;
        }

        public async Task<int> MarkAllAsReadAsync(int labId, int userId)
        {
            var notifications = await _db.Notifications
                .Where(n => n.LabID == labId && n.UserID == userId && !n.IsRead)
                .ToListAsync();

            foreach (var notification in notifications)
                notification.IsRead = true;

            if (notifications.Count > 0)
                await _db.SaveChangesAsync();

            try
            {
                await _publisher.PublishAllReadAsync(userId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to publish all-read event for user {UserId}.", userId);
            }

            return notifications.Count;
        }

        private static NotificationDto MapToDto(Notification notification) => new()
        {
            NotificationID = notification.NotificationID,
            Type = notification.Type.ToString(),
            Title = notification.Title,
            Body = notification.Body,
            RelatedEntity = notification.RelatedEntity,
            RelatedID = notification.RelatedID,
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt,
            TemplateKey = notification.TemplateKey,
            TemplateData = notification.TemplateData
        };
    }
}
