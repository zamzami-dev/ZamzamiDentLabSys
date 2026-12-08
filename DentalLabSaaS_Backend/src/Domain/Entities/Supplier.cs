using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// الموردون - Suppliers
    /// </summary>
    public class Supplier : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int SupplierID { get; set; }
        public int? LabID { get; set; }
        public string SupplierName { get; set; } = string.Empty;
        public string? SupplierNameAr { get; set; }
        public string? ContactPerson { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab? Lab { get; set; } = null!;
        public ICollection<Material> Materials { get; set; } = new List<Material>();
        public ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
    }
}
