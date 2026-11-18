using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// تنبيهات المخزون - Stock Alerts
    /// </summary>
    public class StockAlert : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int AlertID { get; set; }
        public int? LabID { get; set; }
        public int MaterialID { get; set; }
        public AlertType AlertType { get; set; } = AlertType.LowStock;
        public bool IsResolved { get; set; } = false;
        public DateTime? ResolvedAt { get; set; }

        // Navigation Properties
        public Lab? Lab { get; set; } = null!;
        public Material Material { get; set; } = null!;
    }
}
