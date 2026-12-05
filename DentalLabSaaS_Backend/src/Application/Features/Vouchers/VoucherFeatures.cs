using Application.Common.Exceptions;
using Application.Common.Services;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Vouchers
{
    // ============================ Commands ============================

    public record CreateVoucherCommandData
    {
        public int LabID { get; set; }
        public string Type { get; set; } = "Payment"; // Receipt/Payment
        public decimal Amount { get; set; }
        public string? Reference { get; set; }
        public string? Description { get; set; }
        public string? Notes { get; set; }
        public int CashAccountID { get; set; }
        public DateTime VoucherDate { get; set; } = DateTime.UtcNow;
        public string? PartyType { get; set; }
        public int? PartyID { get; set; }
        public string? PartyName { get; set; }
        public int? UserID { get; set; }
    }

    public record CreateVoucherCommand(CreateVoucherCommandData Data) : IRequest<int>;

    public class CreateVoucherCommandHandler : IRequestHandler<CreateVoucherCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CreateVoucherCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<int> Handle(CreateVoucherCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            VoucherRules.ValidateType(data.Type);
            VoucherRules.ValidateAmount(data.Amount);

            var account = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(data.CashAccountID);
            if (account == null || account.LabID != data.LabID)
                throw new NotFoundException(nameof(CashAccount), data.CashAccountID);

            // The MediatR TransactionBehavior already wraps this command in a transaction.
            var year = data.VoucherDate.Year;
            var documentType = data.Type == "Receipt" ? "RCV" : "PAY";
            var number = await DocumentNumberGenerator.NextAsync(
                _unitOfWork, data.LabID, documentType, $"{documentType}-{year}", year);

            var voucher = new Voucher
            {
                LabID = data.LabID,
                VoucherNumber = number,
                Type = data.Type,
                Amount = data.Amount,
                Reference = data.Reference,
                Description = data.Description,
                Notes = data.Notes,
                PartyType = data.PartyType,
                PartyID = data.PartyID,
                PartyName = data.PartyName,
                CashAccountID = data.CashAccountID,
                VoucherDate = data.VoucherDate,
                Status = "Draft",
                CreatedByUserID = data.UserID
            };

            await _unitOfWork.Repository<Voucher>().AddAsync(voucher);
            await _unitOfWork.SaveChangesAsync();
            return voucher.VoucherID;
        }
    }

    public record UpdateVoucherCommandData
    {
        public int VoucherID { get; set; }
        public string Type { get; set; } = "Payment";
        public decimal Amount { get; set; }
        public string? Reference { get; set; }
        public string? Description { get; set; }
        public string? Notes { get; set; }
        public int CashAccountID { get; set; }
        public DateTime VoucherDate { get; set; } = DateTime.UtcNow;
        public string? PartyType { get; set; }
        public int? PartyID { get; set; }
        public string? PartyName { get; set; }
    }

    public record UpdateVoucherCommand(UpdateVoucherCommandData Data, int LabID) : IRequest<bool>;

    public class UpdateVoucherCommandHandler : IRequestHandler<UpdateVoucherCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public UpdateVoucherCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(UpdateVoucherCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            var voucher = await _unitOfWork.Repository<Voucher>().GetByIdAsync(data.VoucherID);
            if (voucher == null || voucher.LabID != request.LabID)
                throw new NotFoundException(nameof(Voucher), data.VoucherID);
            if (voucher.Status != "Draft")
                throw new ValidationException(new[] { "Only draft vouchers can be edited." });

            VoucherRules.ValidateType(data.Type);
            VoucherRules.ValidateAmount(data.Amount);

            var account = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(data.CashAccountID);
            if (account == null || account.LabID != voucher.LabID)
                throw new NotFoundException(nameof(CashAccount), data.CashAccountID);

            voucher.Type = data.Type;
            voucher.Amount = data.Amount;
            voucher.Reference = data.Reference;
            voucher.Description = data.Description;
            voucher.Notes = data.Notes;
            voucher.CashAccountID = data.CashAccountID;
            voucher.VoucherDate = data.VoucherDate;
            voucher.PartyType = data.PartyType;
            voucher.PartyID = data.PartyID;
            voucher.PartyName = data.PartyName;
            voucher.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.Repository<Voucher>().UpdateAsync(voucher);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteVoucherCommand(int VoucherID, int LabID) : IRequest<bool>;

    public class DeleteVoucherCommandHandler : IRequestHandler<DeleteVoucherCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public DeleteVoucherCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(DeleteVoucherCommand request, CancellationToken cancellationToken)
        {
            var voucher = await _unitOfWork.Repository<Voucher>().GetByIdAsync(request.VoucherID);
            if (voucher == null || voucher.LabID != request.LabID)
                throw new NotFoundException(nameof(Voucher), request.VoucherID);
            if (voucher.Status != "Draft")
                throw new ValidationException(new[] { "Only draft vouchers can be deleted. Cancel a posted voucher instead." });

            voucher.IsDeleted = true;
            voucher.DeletedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Voucher>().UpdateAsync(voucher);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record PostVoucherCommand(int VoucherID, int LabID, int? UserID = null) : IRequest<bool>;

    public class PostVoucherCommandHandler : IRequestHandler<PostVoucherCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public PostVoucherCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(PostVoucherCommand request, CancellationToken cancellationToken)
        {
            var voucher = await _unitOfWork.Repository<Voucher>().GetByIdAsync(request.VoucherID);
            if (voucher == null || voucher.LabID != request.LabID)
                throw new NotFoundException(nameof(Voucher), request.VoucherID);
            if (voucher.Status != "Draft")
                throw new ValidationException(new[] { "Only draft vouchers can be posted." });

            var account = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(voucher.CashAccountID);
            if (account == null) throw new NotFoundException(nameof(CashAccount), voucher.CashAccountID);

            var isReceipt = voucher.Type == "Receipt";
            var transaction = new CashTransaction
            {
                LabID = voucher.LabID,
                CashAccountID = voucher.CashAccountID,
                TransactionDate = voucher.VoucherDate,
                Direction = isReceipt ? CashDirection.In : CashDirection.Out,
                Amount = voucher.Amount,
                Category = isReceipt ? CashTransactionCategory.ReceiptVoucher : CashTransactionCategory.PaymentVoucher,
                PartyType = VoucherRules.ParsePartyType(voucher.PartyType),
                PartyID = voucher.PartyID,
                PartyName = voucher.PartyName,
                Reference = voucher.Reference,
                Description = voucher.Description ?? (isReceipt ? "Receipt voucher" : "Payment voucher"),
                SourceType = "Voucher",
                SourceID = voucher.VoucherID,
                CreatedByUserID = request.UserID
            };

            await _unitOfWork.Repository<CashTransaction>().AddAsync(transaction);
            await _unitOfWork.SaveChangesAsync();

            voucher.CashTransactionID = transaction.CashTransactionID;
            voucher.Status = "Posted";
            voucher.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Voucher>().UpdateAsync(voucher);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record CancelVoucherCommand(int VoucherID, int LabID, int? UserID = null) : IRequest<bool>;

    public class CancelVoucherCommandHandler : IRequestHandler<CancelVoucherCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CancelVoucherCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(CancelVoucherCommand request, CancellationToken cancellationToken)
        {
            var voucher = await _unitOfWork.Repository<Voucher>().GetByIdAsync(request.VoucherID);
            if (voucher == null || voucher.LabID != request.LabID)
                throw new NotFoundException(nameof(Voucher), request.VoucherID);
            if (voucher.Status == "Cancelled") return false;

            if (voucher.Status == "Posted" && voucher.CashTransactionID.HasValue)
            {
                var original = await _unitOfWork.Repository<CashTransaction>()
                    .GetByIdAsync(voucher.CashTransactionID.Value);

                if (original != null)
                {
                    await _unitOfWork.Repository<CashTransaction>().AddAsync(new CashTransaction
                    {
                        LabID = original.LabID,
                        CashAccountID = original.CashAccountID,
                        TransactionDate = DateTime.UtcNow,
                        Direction = original.Direction == CashDirection.In ? CashDirection.Out : CashDirection.In,
                        Amount = original.Amount,
                        Category = CashTransactionCategory.Adjustment,
                        PartyType = original.PartyType,
                        PartyID = original.PartyID,
                        PartyName = original.PartyName,
                        Reference = original.Reference,
                        Description = $"Cancellation of voucher {voucher.VoucherNumber}",
                        SourceType = "VoucherCancel",
                        SourceID = voucher.VoucherID,
                        CreatedByUserID = request.UserID
                    });
                }
            }

            voucher.Status = "Cancelled";
            voucher.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Voucher>().UpdateAsync(voucher);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    // ============================ Queries ============================

    public record GetVouchersQuery(
        int LabID,
        string? Type = null,
        string? Status = null,
        string? SearchTerm = null,
        int Page = 1,
        int PageSize = 25) : IRequest<IEnumerable<VoucherDto>>;

    public class GetVouchersQueryHandler : IRequestHandler<GetVouchersQuery, IEnumerable<VoucherDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetVouchersQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<IEnumerable<VoucherDto>> Handle(GetVouchersQuery request, CancellationToken cancellationToken)
        {
            var vouchers = await _unitOfWork.Repository<Voucher>()
                .FindAsync(v => v.LabID == request.LabID);

            var query = vouchers.AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Type))
                query = query.Where(v => v.Type == request.Type);

            if (!string.IsNullOrWhiteSpace(request.Status))
                query = query.Where(v => v.Status == request.Status);

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.ToLowerInvariant();
                query = query.Where(v =>
                    (v.VoucherNumber ?? "").ToLowerInvariant().Contains(term) ||
                    (v.PartyName ?? "").ToLowerInvariant().Contains(term) ||
                    (v.Reference ?? "").ToLowerInvariant().Contains(term));
            }

            var accountIds = query.Select(v => v.CashAccountID).Distinct().ToList();
            var accounts = await _unitOfWork.Repository<CashAccount>().GetAllAsync();
            var accountNames = accounts
                .Where(a => accountIds.Contains(a.CashAccountID))
                .ToDictionary(a => a.CashAccountID, a => a.Name);

            return query
                .OrderByDescending(v => v.VoucherDate)
                .ThenByDescending(v => v.VoucherID)
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToList()
                .Select(v => new VoucherDto
                {
                    VoucherID = v.VoucherID,
                    VoucherNumber = v.VoucherNumber,
                    Type = v.Type,
                    Amount = v.Amount,
                    Reference = v.Reference,
                    Description = v.Description,
                    Notes = v.Notes,
                    PartyType = v.PartyType,
                    PartyID = v.PartyID,
                    PartyName = v.PartyName,
                    CashAccountID = v.CashAccountID,
                    CashAccountName = accountNames.TryGetValue(v.CashAccountID, out var name) ? name : "",
                    CashTransactionID = v.CashTransactionID,
                    VoucherDate = v.VoucherDate.ToString("yyyy-MM-dd"),
                    Status = v.Status
                })
                .ToList();
        }
    }

    public record GetVoucherByIdQuery(int VoucherID, int LabID) : IRequest<VoucherDto?>;

    public class GetVoucherByIdQueryHandler : IRequestHandler<GetVoucherByIdQuery, VoucherDto?>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetVoucherByIdQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<VoucherDto?> Handle(GetVoucherByIdQuery request, CancellationToken cancellationToken)
        {
            var voucher = await _unitOfWork.Repository<Voucher>().GetByIdAsync(request.VoucherID);
            if (voucher == null || voucher.LabID != request.LabID) return null;

            var account = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(voucher.CashAccountID);

            return new VoucherDto
            {
                VoucherID = voucher.VoucherID,
                VoucherNumber = voucher.VoucherNumber,
                Type = voucher.Type,
                Amount = voucher.Amount,
                Reference = voucher.Reference,
                Description = voucher.Description,
                Notes = voucher.Notes,
                PartyType = voucher.PartyType,
                PartyID = voucher.PartyID,
                PartyName = voucher.PartyName,
                CashAccountID = voucher.CashAccountID,
                CashAccountName = account?.Name ?? "",
                CashTransactionID = voucher.CashTransactionID,
                VoucherDate = voucher.VoucherDate.ToString("yyyy-MM-dd"),
                Status = voucher.Status
            };
        }
    }

    // ============================ Shared rules ============================

    internal static class VoucherRules
    {
        public static void ValidateType(string type)
        {
            if (type != "Receipt" && type != "Payment")
                throw new ValidationException(new[] { "Voucher type must be 'Receipt' or 'Payment'." });
        }

        public static void ValidateAmount(decimal amount)
        {
            if (amount <= 0)
                throw new ValidationException(new[] { "Voucher amount must be greater than zero." });
        }

        public static PartyType? ParsePartyType(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return Enum.TryParse<PartyType>(value, true, out var parsed) ? parsed : PartyType.Other;
        }
    }
}
