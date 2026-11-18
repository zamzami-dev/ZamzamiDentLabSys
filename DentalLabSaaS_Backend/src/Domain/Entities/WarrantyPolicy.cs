using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// سياسات الضمان - Warranty Policies
    /// </summary>
    public class WarrantyPolicy : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PolicyID { get; set; }
        public int LabID { get; set; }
        public int? ProductID { get; set; }
        public byte WarrantyMonths { get; set; } = 12;
        public string? CoverageDetails { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public Product? Product { get; set; }
    }
}
