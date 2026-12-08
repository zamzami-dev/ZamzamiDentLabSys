using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// فئات المنتجات - Product Categories
    /// </summary>
    public class ProductCategory : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CategoryID { get; set; }
        public int? LabID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? CategoryNameAr { get; set; }
        public string? Description { get; set; }

        // Navigation Properties
        public Lab? Lab { get; set; } = null!;
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
