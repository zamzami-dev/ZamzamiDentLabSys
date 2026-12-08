using Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// المرضى - Patients
    /// </summary>
    public class Patient : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PatientID { get; set; }
        public int LabID { get; set; }
        public int? ClinicID { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? FirstNameAr { get; set; }
        public string? LastNameAr { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public Gender? Gender { get; set; }
        public string? Phone { get; set; }
        public string? Notes { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public Clinic? Clinic { get; set; } = null!;
        public ICollection<Case> Cases { get; set; } = new List<Case>();
    }
}
