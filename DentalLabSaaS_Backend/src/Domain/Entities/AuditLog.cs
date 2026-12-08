using Domain.Entities;
using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// سجل التدقيق - Audit Log
    /// </summary>
    public class AuditLog
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long LogID { get; set; }
        public int LabID { get; set; }
        public string TableName { get; set; } = string.Empty;
        public int RecordID { get; set; }
        public AuditAction Action { get; set; }
        public int? ChangedByUserID { get; set; }
        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
        public string? OldValues { get; set; }
        public string? NewValues { get; set; }
    }
}

