using Application.Common.Exceptions;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Expenses.Commands
{
    public record CancelExpenseCommand(int ExpenseID, int LabID, int? UserID = null) : IRequest<bool>;

    public class CancelExpenseCommandHandler : IRequestHandler<CancelExpenseCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CancelExpenseCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> Handle(CancelExpenseCommand request, CancellationToken cancellationToken)
        {
            var expense = await _unitOfWork.Repository<Expense>().GetByIdAsync(request.ExpenseID);
            if (expense == null || expense.LabID != request.LabID)
                throw new NotFoundException(nameof(Expense), request.ExpenseID);
            if (expense.Status == ExpenseStatus.Cancelled) return false;

            var original = (await _unitOfWork.Repository<CashTransaction>().FindAsync(
                t => t.SourceType == "Expense" && t.SourceID == expense.ExpenseID)).FirstOrDefault();

            if (original != null)
            {
                await _unitOfWork.Repository<CashTransaction>().AddAsync(new CashTransaction
                {
                    LabID = original.LabID,
                    CashAccountID = original.CashAccountID,
                    TransactionDate = DateTime.UtcNow,
                    Direction = CashDirection.In,
                    Amount = original.Amount,
                    Category = CashTransactionCategory.Adjustment,
                    PartyType = original.PartyType,
                    PartyID = original.PartyID,
                    PartyName = original.PartyName,
                    Reference = original.Reference,
                    Description = $"Cancellation of expense #{expense.ExpenseID}",
                    SourceType = "ExpenseCancel",
                    SourceID = expense.ExpenseID,
                    CreatedByUserID = request.UserID
                });
            }

            expense.Status = ExpenseStatus.Cancelled;
            expense.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Expense>().UpdateAsync(expense);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
