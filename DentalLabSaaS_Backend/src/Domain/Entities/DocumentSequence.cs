using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// عدّاد ترقيم المستندات لكل مختبر ونوع وسنة - Per-lab document numbering counter.
    /// Used by purchases, vouchers, expenses, salaries and custody to generate
    /// concurrency-safe sequential numbers.
    /// </summary>
    public class DocumentSequence
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int DocumentSequenceID { get; set; }
        public int LabID { get; set; }
        public string DocumentType { get; set; } = string.Empty;
        public int Year { get; set; }
        public int LastNumber { get; set; }
    }
}
