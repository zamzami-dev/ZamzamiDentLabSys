using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// ربط المواد بالمنتجات - Product Materials (BOM)
    /// </summary>
    public class ProductMaterial
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ID { get; set; }
        public int ProductID { get; set; }
        public int? MaterialID { get; set; }
        public decimal QtyPerUnit { get; set; } = 0;
        public string? Notes { get; set; }

        // Navigation Properties
        public Product Product { get; set; } = null!;
        public Material? Material { get; set; } = null!;
    }
}
