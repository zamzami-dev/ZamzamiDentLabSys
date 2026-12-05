using Domain.Enums;
using Microsoft.AspNetCore.Identity;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// المستخدمون - Users
    /// </summary>
    public class User : IdentityUser<int>, ISoftDelete
    {
        //[Key]
        //[DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        //public int UserID { get; set; }
        public int LabID { get; set; }
        //public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public int RoleId { get; set; } 
        public int? LinkedEntityID { get; set; }
        public string? LinkedEntityType { get; set; }
        public decimal MonthlySalary { get; set; } = 0;
        public DateTime? LastLogin { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public Lab Lab { get; set; } = null!;
        public Role Role { get; set; } 
        public ICollection<Case> CreatedCases { get; set; } = new List<Case>();
        public ICollection<Invoice> CreatedInvoices { get; set; } = new List<Invoice>();
        public ICollection<Payment> ReceivedPayments { get; set; } = new List<Payment>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    }
}
