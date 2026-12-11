using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// المختبر الرئيسي - مستأجر النظام
    /// Lab - Main Tenant
    /// </summary>
    public class Lab : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int LabID { get; set; }
        public string LabCode { get; set; } = string.Empty;
        public string LabName { get; set; } = string.Empty;
        public string? LabNameAr { get; set; }
        public string OwnerName { get; set; } = string.Empty;
        public string? OwnerNameAr { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? AddressAr { get; set; }
        public string? Country { get; set; }
        public string? CountryAr { get; set; }
        public string? City { get; set; }
        public string? CityAr { get; set; }
        public string? LogoURL { get; set; }

        // Print / report header and footer settings
        public string? PrintHeaderText { get; set; }
        public string? PrintHeaderTextAr { get; set; }
        public string? PrintFooterText { get; set; }
        public string? PrintFooterTextAr { get; set; }
        public bool PrintShowLogo { get; set; } = true;
        public bool PrintShowLabName { get; set; } = true;
        public bool PrintShowAddress { get; set; } = true;
        public bool PrintShowPhone { get; set; } = true;
        public bool PrintShowEmail { get; set; } = true;
        public bool PrintShowDate { get; set; } = true;
        public bool PrintShowUserName { get; set; } = true;
        public bool PrintShowPageNumbers { get; set; } = true;
        public string PrintPaperSize { get; set; } = "A4";
        public string PrintOrientation { get; set; } = "Portrait";
        /// <summary>
        /// رمز العملة ISO 4217 المستخدم في عرض المبالغ - ISO 4217 currency code used for money display.
        /// </summary>
        public string Currency { get; set; } = "YER";
        /// <summary>Days the dentist has to answer a sent trial before it is flagged overdue.</summary>
        public int TrialSlaDays { get; set; } = 3;
        public SubscriptionPlan SubscriptionPlan { get; set; } = SubscriptionPlan.Basic;
        public DateTime? SubscriptionExpiry { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public ICollection<User> Users { get; set; } = new List<User>();
        public ICollection<Clinic> Clinics { get; set; } = new List<Clinic>();
        public ICollection<Product> Products { get; set; } = new List<Product>();
        public ICollection<Case> Cases { get; set; } = new List<Case>();
        public ICollection<Technician> Technicians { get; set; } = new List<Technician>();
        public ICollection<Material> Materials { get; set; } = new List<Material>();
        public ICollection<Supplier> Suppliers { get; set; } = new List<Supplier>();
        public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
        public ICollection<NotificationRule> NotificationRules { get; set; } = new List<NotificationRule>();
    }
}
