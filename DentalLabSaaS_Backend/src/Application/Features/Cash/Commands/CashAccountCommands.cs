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
    public record CreateCashAccountCommand(CreateCashAccountCommandData Data) : IRequest<int>;

    public class CreateCashAccountCommandHandler : IRequestHandler<CreateCashAccountCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreateCashAccountCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreateCashAccountCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;

            var duplicate = await _unitOfWork.Repository<CashAccount>()
                .ExistsAsync(a => a.LabID == labId && a.Name.ToLower() == data.Name.Trim().ToLower());
            if (duplicate)
                throw new ValidationException(new[]
                {
                    new ValidationFailure("Name", "A cash account with this name already exists.")
                });

            var account = new CashAccount
            {
                LabID = labId,
                Name = data.Name.Trim(),
                NameAr = data.NameAr,
                Type = data.Type,
                OpeningBalance = data.OpeningBalance,
                IsActive = data.IsActive
            };

            await _unitOfWork.Repository<CashAccount>().AddAsync(account);
            await _unitOfWork.SaveChangesAsync();
            return account.CashAccountID;
        }
    }

    public record UpdateCashAccountCommand(UpdateCashAccountCommandData Data) : IRequest<bool>;

    public class UpdateCashAccountCommandHandler : IRequestHandler<UpdateCashAccountCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public UpdateCashAccountCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(UpdateCashAccountCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;

            var account = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(data.CashAccountID);
            if (account == null) throw new NotFoundException(nameof(CashAccount), data.CashAccountID);
            if (account.LabID != labId) throw new ForbiddenAccessException();

            var duplicate = await _unitOfWork.Repository<CashAccount>()
                .ExistsAsync(a => a.LabID == labId
                                  && a.CashAccountID != account.CashAccountID
                                  && a.Name.ToLower() == data.Name.Trim().ToLower());
            if (duplicate)
                throw new ValidationException(new[]
                {
                    new ValidationFailure("Name", "A cash account with this name already exists.")
                });

            var transactions = (await _unitOfWork.Repository<CashTransaction>()
                .FindAsync(t => t.CashAccountID == account.CashAccountID)).ToList();

            var delta = data.OpeningBalance - account.OpeningBalance;
            if (transactions.Count == 0)
            {
                account.OpeningBalance = data.OpeningBalance;
            }
            else if (delta != 0)
            {
                // Opening balances cannot be edited directly once movements exist; the
                // difference is posted as an explicit adjustment movement instead.
                await _unitOfWork.Repository<CashTransaction>().AddAsync(new CashTransaction
                {
                    LabID = labId,
                    CashAccountID = account.CashAccountID,
                    TransactionDate = _dateTime.Now,
                    Direction = delta > 0 ? CashDirection.In : CashDirection.Out,
                    Amount = Math.Abs(delta),
                    Category = CashTransactionCategory.Adjustment,
                    Description = "Opening balance adjustment",
                    SourceType = "Adjustment",
                    CreatedByUserID = _currentUser.UserId
                });
            }

            account.Name = data.Name.Trim();
            account.NameAr = data.NameAr;
            account.Type = data.Type;
            account.IsActive = data.IsActive;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteCashAccountCommand(int CashAccountID) : IRequest<bool>;

    public class DeleteCashAccountCommandHandler : IRequestHandler<DeleteCashAccountCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public DeleteCashAccountCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(DeleteCashAccountCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();

            var account = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(request.CashAccountID);
            if (account == null) throw new NotFoundException(nameof(CashAccount), request.CashAccountID);
            if (account.LabID != labId) throw new ForbiddenAccessException();

            var hasTransactions = await _unitOfWork.Repository<CashTransaction>()
                .ExistsAsync(t => t.CashAccountID == account.CashAccountID);

            if (hasTransactions)
            {
                // Posted movements are immutable, so the account is deactivated instead of removed.
                account.IsActive = false;
            }
            else
            {
                await _unitOfWork.Repository<CashAccount>().DeleteAsync(account);
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
