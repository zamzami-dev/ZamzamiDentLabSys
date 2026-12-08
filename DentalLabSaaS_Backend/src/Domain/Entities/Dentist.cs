using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// الأطباء - Dentists
    /// </summary>
    public class Dentist : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int DentistID { get; set; }
        public int LabID { get; set; }
        public int? ClinicID { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? FirstNameAr { get; set; }
        public string? LastNameAr { get; set; }
        public string? Specialty { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? LicenseNumber { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public Clinic? Clinic { get; set; } = null!;
        public ICollection<Case> Cases { get; set; } = new List<Case>();
    }
}
