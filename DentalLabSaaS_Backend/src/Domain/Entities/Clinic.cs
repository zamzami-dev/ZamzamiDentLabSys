using Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// العيادات - Clinics
    /// </summary>
    public class Clinic : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ClinicID { get; set; }
        public int LabID { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public string? ClinicNameAr { get; set; }
        public string? ContactPerson { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? TaxNumber { get; set; }
        public PaymentTerms PaymentTerms { get; set; } = PaymentTerms.Net30;
        public decimal CreditLimit { get; set; } = 0;
        public decimal BalanceDue { get; set; } = 0;
        public bool PortalEnabled { get; set; } = false;
        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public ICollection<Dentist> Dentists { get; set; } = new List<Dentist>();
        public ICollection<Patient> Patients { get; set; } = new List<Patient>();
        public ICollection<Case> Cases { get; set; } = new List<Case>();
        public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    }
}
