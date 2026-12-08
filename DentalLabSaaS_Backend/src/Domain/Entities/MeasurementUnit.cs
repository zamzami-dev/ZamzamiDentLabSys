using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// وحدات القياس - Units of measure
    /// </summary>
    public class MeasurementUnit : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int UnitID { get; set; }
        public int? LabID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string Symbol { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;

        // Navigation Properties
        public Lab? Lab { get; set; }
        public ICollection<Material> Materials { get; set; } = new List<Material>();
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
