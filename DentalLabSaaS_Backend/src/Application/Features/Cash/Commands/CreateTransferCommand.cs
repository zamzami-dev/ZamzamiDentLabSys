using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using FluentValidation.Results;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Cash.Commands
{
    public record CreateTransferCommand(CreateTransferCommandData Data) : IRequest<Guid>;

    public class CreateTransferCommandHandler : IRequestHandler<CreateTransferCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public CreateTransferCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<Guid> Handle(CreateTransferCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;

            if (data.FromCashAccountID == data.ToCashAccountID)
                throw new ValidationException(new[]
                {
                    new ValidationFailure("ToCashAccountID", "Source and destination accounts must be different.")
                });

            var from = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(data.FromCashAccountID);
            var to = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(data.ToCashAccountID);
            if (from == null) throw new NotFoundException(nameof(CashAccount), data.FromCashAccountID);
            if (to == null) throw new NotFoundException(nameof(CashAccount), data.ToCashAccountID);
            if (from.LabID != labId || to.LabID != labId) throw new ForbiddenAccessException();
            if (!from.IsActive || !to.IsActive)
                throw new ValidationException(new[]
                {
                    new ValidationFailure("CashAccountID", "Both accounts must be active.")
                });

            var fromTransactions = (await _unitOfWork.Repository<CashTransaction>()
                .FindAsync(t => t.CashAccountID == from.CashAccountID)).ToList();
            var available = CashLedger.CalculateBalance(from, fromTransactions);
            if (data.Amount > available)
                throw new ValidationException(new[]
                {
                    new ValidationFailure("Amount", $"Insufficient balance. Available amount is {available}.")
                });

            var groupId = Guid.NewGuid();
            var date = data.Date ?? _dateTime.Now;
            var description = string.IsNullOrWhiteSpace(data.Description)
                ? $"Transfer from {from.Name} to {to.Name}"
                : data.Description.Trim();

            await _unitOfWork.Repository<CashTransaction>().AddAsync(new CashTransaction
            {
                LabID = labId,
                CashAccountID = from.CashAccountID,
                TransactionDate = date,
                Direction = CashDirection.Out,
                Amount = data.Amount,
                Category = CashTransactionCategory.Transfer,
                Reference = data.Reference,
                Description = description,
                SourceType = "Transfer",
                TransferGroupID = groupId,
                CreatedByUserID = _currentUser.UserId
            });

            await _unitOfWork.Repository<CashTransaction>().AddAsync(new CashTransaction
            {
                LabID = labId,
                CashAccountID = to.CashAccountID,
                TransactionDate = date,
                Direction = CashDirection.In,
                Amount = data.Amount,
                Category = CashTransactionCategory.Transfer,
                Reference = data.Reference,
                Description = description,
                SourceType = "Transfer",
                TransferGroupID = groupId,
                CreatedByUserID = _currentUser.UserId
            });

            await _unitOfWork.SaveChangesAsync();
            return groupId;
        }
    }
}
