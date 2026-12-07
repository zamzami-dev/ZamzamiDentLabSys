using Domain.Enums;
using System;
using System.Collections.Generic;

namespace Domain.Interfaces.Services
{
    /// <summary>
    /// طلب إرسال إشعار واحد. عند ترك DirectUserID فارغاً يتم تحديد الجمهور
    /// من قواعد الإشعارات، مع إضافة AdditionalUserIDs دائماً (مثل الفني المسؤول).
    /// </summary>
    public sealed class NotificationDispatch
    {
        public int LabID { get; init; }
        public NotificationType Type { get; init; }
        public string Title { get; init; } = string.Empty;
        public string? Body { get; init; }
        public string? RelatedEntity { get; init; }
        public int? RelatedID { get; init; }
        public string? TemplateKey { get; init; }
        public string? TemplateData { get; init; }
        public string? DedupeKey { get; init; }
        public int? DirectUserID { get; init; }
        public IReadOnlyCollection<int> AdditionalUserIDs { get; init; } = Array.Empty<int>();
    }
}
