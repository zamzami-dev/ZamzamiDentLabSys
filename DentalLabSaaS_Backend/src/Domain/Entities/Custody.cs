using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>عهد - Cash or materials custody.</summary>
    public class Custody : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CustodyID { get; set; }
        public int LabID { get; set; }
        public string CustodyNumber { get; set; } = string.Empty;
        public int? EmployeeID { get; set; }
        public CustodyType Type { get; set; } = CustodyType.Cash;
        public decimal Amount { get; set; }
        public string? Purpose { get; set; }
        public CustodyStatus Status { get; set; } = CustodyStatus.Open;
        public int CashAccountID { get; set; }
        public int? CashTransactionID { get; set; }
        public string? Notes { get; set; }
        public DateTime CustodyDate { get; set; } = DateTime.UtcNow;
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public decimal? CashAccountIDNavigation { get; set; }
        public CashAccount? CashAccount { get; set; }
        public CashTransaction? CashTransaction { get; set; }
        public ICollection<CustodySettlement> Settlements { get; set; } = new List<CustodySettlement>();
    }
}