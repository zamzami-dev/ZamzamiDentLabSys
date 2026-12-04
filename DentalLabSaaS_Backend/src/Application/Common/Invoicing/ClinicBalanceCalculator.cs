using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using System.Linq;
using System.Threading.Tasks;

namespace Application.Common.Invoicing
{
    /// <summary>
    /// Keeps the denormalised <see cref="Clinic.BalanceDue"/> column in sync with the
    /// clinic's non-cancelled invoices. The value is always derived, never incremented,
    /// so repeated calls are safe.
    /// </summary>
    public static class ClinicBalanceCalculator
    {
        public static async Task RecalculateAsync(IUnitOfWork unitOfWork, int clinicId)
        {
            var clinic = await unitOfWork.Repository<Clinic>().GetByIdAsync(clinicId);
            if (clinic == null) return;

            var invoices = await unitOfWork.Repository<Invoice>()
                .FindAsync(i => i.ClinicID == clinicId
                                && !i.IsDeleted
                                && i.Status != InvoiceStatus.Cancelled);

            clinic.BalanceDue = invoices.Sum(i => i.Balance);
        }
    }
}
