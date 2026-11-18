using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// دليل الظلال - Shade Guide
    /// </summary>
    public class ShadeGuide
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ShadeID { get; set; }
        public string System { get; set; } = string.Empty;
        public string ShadeCode { get; set; } = string.Empty;
        public string? Description { get; set; }

        // Navigation Properties
        public ICollection<CaseItem> CaseItems { get; set; } = new List<CaseItem>();
    }
}
