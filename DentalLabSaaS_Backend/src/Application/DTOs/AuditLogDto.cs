using System;

namespace Application.DTOs
{
    /// <summary>Read model for the audit trail shown to owners/administrators.</summary>
    public class AuditLogDto
    {
        public long LogID { get; set; }
        public string TableName { get; set; } = string.Empty;
        public int RecordID { get; set; }
        public string Action { get; set; } = string.Empty;
        public int? ChangedByUserID { get; set; }
        public string? ChangedByUserName { get; set; }
        public DateTime ChangedAt { get; set; }
        public string? OldValues { get; set; }
        public string? NewValues { get; set; }
    }
}
