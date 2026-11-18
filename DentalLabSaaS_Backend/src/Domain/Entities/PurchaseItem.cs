using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class PurchaseItem
    {

        
            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
            public int PurchaseItemID { get; set; }

            [Required]
            public int PurchaseID { get; set; }

            [Required]
            public int MaterialID { get; set; }

            [Required]
            [Column(TypeName = "decimal(12, 3)")]
            public decimal Qty { get; set; }

            [Required]
            [Column(TypeName = "decimal(10, 4)")]
            public decimal UnitCost { get; set; }

            // حقل محسوب (محدد للقراءة فقط في الكود لأن قاعدة البيانات تولده تلقائياً)
            [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
            [Column(TypeName = "decimal(22, 7)")] // الـ Context سيتكفل بالدقة المطلوبة لحاصل الضرب
            public decimal LineTotal { get; private set; }

            // --- علاقات الـ Navigation Properties ---

            [ForeignKey(nameof(PurchaseID))]
            public virtual Purchase Purchase { get; set; } = null!;

            [ForeignKey(nameof(MaterialID))]
            public virtual Material Material { get; set; } = null!;
        }
    }

