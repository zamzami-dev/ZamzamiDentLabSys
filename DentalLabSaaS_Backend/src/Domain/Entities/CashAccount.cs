using Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// حساب خزينة (صندوق نقدي أو حساب بنكي) - Cash or bank account.
    /// The current balance is derived from <see cref="CashTransaction"/> rows and the
    /// opening balance; it is never stored.
    /// </summary>
    public class CashAccount : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CashAccountID { get; set; }
        public int LabID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public CashAccountType Type { get; set; } = CashAccountType.Cash;
        public decimal OpeningBalance { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public ICollection<CashTransaction> Transactions { get; set; } = new List<CashTransaction>();
    }
}
