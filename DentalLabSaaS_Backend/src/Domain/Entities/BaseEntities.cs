using System;

namespace Domain.Entities
{
    /// <summary>
    /// الكيان الأساسي مع التدقيق - Base Auditable Entity
    /// </summary>
    public abstract class AuditableEntity
    {
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// واجهة الحذف الناعم - Soft Delete Interface
    /// </summary>
    public interface ISoftDelete
    {
        bool IsDeleted { get; set; }
        DateTime? DeletedAt { get; set; }
    }
}
