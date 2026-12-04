using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// مرفقات طلب الحالة (صور/ملفات الطبعة) - Case Request Attachments
    /// </summary>
    public class CaseRequestAttachment : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int AttachmentID { get; set; }
        public int CaseRequestID { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string StoredFileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long FileSize { get; set; }

        // Navigation Properties
        public CaseRequest CaseRequest { get; set; } = null!;
    }
}
