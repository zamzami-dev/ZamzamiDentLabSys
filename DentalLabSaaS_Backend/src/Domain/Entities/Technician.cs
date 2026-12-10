using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// الفنيون - Technicians
    /// </summary>
    public class Technician : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int TechnicianID { get; set; }
        public int LabID { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? FirstNameAr { get; set; }
        public string? LastNameAr { get; set; }
        public string? Specialization { get; set; }
        public decimal HourlyRate { get; set; } = 0;
        public decimal MonthlySalary { get; set; } = 0;
        /// <summary>
        /// أقصى عدد خطوات مفتوحة يُتوقع أن يعمل عليها الفني في وقت واحد.
        /// يُستخدم في تقرير عبء العمل لاحتساب نسبة الاستغلال.
        /// </summary>
        public int DailyCapacity { get; set; } = 8;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? HiredAt { get; set; }
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public ICollection<CaseStep> CaseSteps { get; set; } = new List<CaseStep>();
    }
}
