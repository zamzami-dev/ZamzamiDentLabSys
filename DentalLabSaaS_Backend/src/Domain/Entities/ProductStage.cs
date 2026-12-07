using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// مسار مراحل المنتج - Product Routing.
    /// يحدد المراحل التي يمر بها كل منتج وترتيبها، وتُولّد منها مهام المراحل عند إضافة المنتج إلى الحالة.
    /// </summary>
    public class ProductStage : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ProductStageID { get; set; }
        public int ProductID { get; set; }
        public int StageTypeID { get; set; }
        public byte SortOrder { get; set; } = 1;
        public bool IsRequired { get; set; } = true;

        // Navigation Properties
        public Product Product { get; set; } = null!;
        public WorkStageType StageType { get; set; } = null!;
    }
}
