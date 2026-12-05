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

namespace Application.Features.Purchases
{
    // ============================ Commands ============================

    public record PurchaseItemData
    {
        public int MaterialID { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitCost { get; set; }
    }

    public record CreatePurchaseCommandData
    {
        public int LabID { get; set; }
        public int SupplierID { get; set; }
        public DateTime PurchaseDate { get; set; } = DateTime.UtcNow;
        public DateTime? DueDate { get; set; }
        public string? InvoiceNumber { get; set; }
        public decimal TaxAmount { get; set; }
        public string? Notes { get; set; }
        public int? UserID { get; set; }
        public List<PurchaseItemData> Items { get; set; } = new();
    }

    public record CreatePurchaseCommand(CreatePurchaseCommandData Data) : IRequest<int>;

    public class CreatePurchaseCommandHandler : IRequestHandler<CreatePurchaseCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CreatePurchaseCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<int> Handle(CreatePurchaseCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(data.SupplierID);
            if (supplier == null || supplier.LabID != data.LabID)
                throw new NotFoundException(nameof(Supplier), data.SupplierID);

            if (data.TaxAmount < 0)
                throw new ValidationException(new[] { "Tax amount cannot be negative." });

            var materials = await ValidateItems(_unitOfWork, data.LabID, data.Items);

            var year = data.PurchaseDate.Year;
            var number = await DocumentNumberGenerator.NextAsync(
                _unitOfWork, data.LabID, "PUR", $"PUR-{year}", year);

            var purchase = new Purchase
            {
                LabID = data.LabID,
                PurchaseNumber = number,
                SupplierID = data.SupplierID,
                PurchaseDate = data.PurchaseDate,
                DueDate = data.DueDate,
                InvoiceNumber = data.InvoiceNumber,
                TaxAmount = data.TaxAmount,
                SubTotal = data.Items.Sum(i => i.Qty * i.UnitCost),
                Status = PurchaseStatus.Draft,
                Notes = data.Notes,
                CreatedByUserID = data.UserID
            };

            await _unitOfWork.Repository<Purchase>().AddAsync(purchase);
            await _unitOfWork.SaveChangesAsync();

            foreach (var item in data.Items)
            {
                await _unitOfWork.Repository<PurchaseItem>().AddAsync(new PurchaseItem
                {
                    PurchaseID = purchase.PurchaseID,
                    MaterialID = item.MaterialID,
                    Qty = item.Qty,
                    UnitCost = item.UnitCost,
                    LineTotal = item.Qty * item.UnitCost
                });
            }
            await _unitOfWork.SaveChangesAsync();
            return purchase.PurchaseID;
        }

        internal static async Task<Dictionary<int, Material>> ValidateItems(
            IUnitOfWork unitOfWork, int labId, List<PurchaseItemData> items)
        {
            if (items == null || items.Count == 0)
                throw new ValidationException(new[] { "A purchase needs at least one item." });
            if (items.Any(i => i.Qty <= 0))
                throw new ValidationException(new[] { "Item quantity must be greater than zero." });
            if (items.Any(i => i.UnitCost < 0))
                throw new ValidationException(new[] { "Item unit cost cannot be negative." });
            if (items.GroupBy(i => i.MaterialID).Any(g => g.Count() > 1))
                throw new ValidationException(new[] { "The same material cannot appear twice in one purchase." });

            var result = new Dictionary<int, Material>();
            foreach (var item in items)
            {
                var material = await unitOfWork.Repository<Material>().GetByIdAsync(item.MaterialID);
                if (material == null || material.LabID != labId)
                    throw new NotFoundException(nameof(Material), item.MaterialID);
                result[item.MaterialID] = material;
            }
            return result;
        }
    }

    public record UpdatePurchaseCommandData : CreatePurchaseCommandData
    {
        public int PurchaseID { get; set; }
    }

    public record UpdatePurchaseCommand(UpdatePurchaseCommandData Data) : IRequest<bool>;

    public class UpdatePurchaseCommandHandler : IRequestHandler<UpdatePurchaseCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public UpdatePurchaseCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(UpdatePurchaseCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            var purchase = await _unitOfWork.Repository<Purchase>().GetByIdAsync(data.PurchaseID);
            if (purchase == null || purchase.LabID != data.LabID)
                throw new NotFoundException(nameof(Purchase), data.PurchaseID);
            if (purchase.Status != PurchaseStatus.Draft)
                throw new ValidationException(new[] { "Only draft purchases can be edited." });

            var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(data.SupplierID);
            if (supplier == null || supplier.LabID != purchase.LabID)
                throw new NotFoundException(nameof(Supplier), data.SupplierID);

            await CreatePurchaseCommandHandler.ValidateItems(_unitOfWork, purchase.LabID, data.Items);

            var existingItems = await _unitOfWork.Repository<PurchaseItem>()
                .FindAsync(i => i.PurchaseID == purchase.PurchaseID);
            foreach (var item in existingItems)
                await _unitOfWork.Repository<PurchaseItem>().DeleteAsync(item);

            foreach (var item in data.Items)
            {
                await _unitOfWork.Repository<PurchaseItem>().AddAsync(new PurchaseItem
                {
                    PurchaseID = purchase.PurchaseID,
                    MaterialID = item.MaterialID,
                    Qty = item.Qty,
                    UnitCost = item.UnitCost,
                    LineTotal = item.Qty * item.UnitCost
                });
            }

            purchase.SupplierID = data.SupplierID;
            purchase.PurchaseDate = data.PurchaseDate;
            purchase.DueDate = data.DueDate;
            purchase.InvoiceNumber = data.InvoiceNumber;
            purchase.TaxAmount = data.TaxAmount;
            purchase.SubTotal = data.Items.Sum(i => i.Qty * i.UnitCost);
            purchase.Notes = data.Notes;
            purchase.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.Repository<Purchase>().UpdateAsync(purchase);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeletePurchaseCommand(int PurchaseID, int LabID) : IRequest<bool>;

    public class DeletePurchaseCommandHandler : IRequestHandler<DeletePurchaseCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public DeletePurchaseCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(DeletePurchaseCommand request, CancellationToken cancellationToken)
        {
            var purchase = await _unitOfWork.Repository<Purchase>().GetByIdAsync(request.PurchaseID);
            if (purchase == null || purchase.LabID != request.LabID)
                throw new NotFoundException(nameof(Purchase), request.PurchaseID);
            if (purchase.Status != PurchaseStatus.Draft)
                throw new ValidationException(new[] { "Only draft purchases can be deleted. Cancel a received purchase instead." });

            purchase.IsDeleted = true;
            purchase.DeletedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Purchase>().UpdateAsync(purchase);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record ReceivePurchaseCommand(int PurchaseID, int LabID, int? UserID = null) : IRequest<bool>;

    public class ReceivePurchaseCommandHandler : IRequestHandler<ReceivePurchaseCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public ReceivePurchaseCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(ReceivePurchaseCommand request, CancellationToken cancellationToken)
        {
            var purchase = await _unitOfWork.Repository<Purchase>().GetByIdAsync(request.PurchaseID);
            if (purchase == null || purchase.LabID != request.LabID)
                throw new NotFoundException(nameof(Purchase), request.PurchaseID);
            if (purchase.Status == PurchaseStatus.Received)
                throw new ValidationException(new[] { "This purchase has already been received." });
            if (purchase.Status == PurchaseStatus.Cancelled)
                throw new ValidationException(new[] { "A cancelled purchase cannot be received." });

            var items = (await _unitOfWork.Repository<PurchaseItem>()
                .FindAsync(i => i.PurchaseID == purchase.PurchaseID)).ToList();
            if (items.Count == 0)
                throw new ValidationException(new[] { "Cannot receive a purchase without items." });

            foreach (var item in items)
            {
                var material = await _unitOfWork.Repository<Material>().GetByIdAsync(item.MaterialID);
                if (material == null || material.LabID != purchase.LabID)
                    throw new NotFoundException(nameof(Material), item.MaterialID);

                var newQty = material.QtyOnHand + item.Qty;
                material.UnitCost = newQty > 0
                    ? ((material.QtyOnHand * material.UnitCost) + (item.Qty * item.UnitCost)) / newQty
                    : item.UnitCost;
                material.QtyOnHand = newQty;
                material.LastRestockedAt = DateTime.UtcNow;
                material.UpdatedAt = DateTime.UtcNow;
                await _unitOfWork.Repository<Material>().UpdateAsync(material);

                await _unitOfWork.Repository<InventoryMovement>().AddAsync(new InventoryMovement
                {
                    LabID = purchase.LabID,
                    MaterialID = item.MaterialID,
                    MovementType = MovementType.IN,
                    Qty = item.Qty,
                    UnitCost = item.UnitCost,
                    MovementDate = DateTime.UtcNow,
                    PurchaseID = purchase.PurchaseID,
                    Reference = purchase.PurchaseNumber,
                    Notes = "Purchase received",
                    CreatedByUserID = request.UserID
                });
            }

            purchase.Status = PurchaseStatus.Received;
            purchase.ReceivedAt = DateTime.UtcNow;
            purchase.ReceivedByUserID = request.UserID;
            purchase.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Purchase>().UpdateAsync(purchase);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record CancelPurchaseCommand(int PurchaseID, int LabID, int? UserID = null) : IRequest<bool>;

    public class CancelPurchaseCommandHandler : IRequestHandler<CancelPurchaseCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CancelPurchaseCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(CancelPurchaseCommand request, CancellationToken cancellationToken)
        {
            var purchase = await _unitOfWork.Repository<Purchase>().GetByIdAsync(request.PurchaseID);
            if (purchase == null || purchase.LabID != request.LabID)
                throw new NotFoundException(nameof(Purchase), request.PurchaseID);
            if (purchase.Status == PurchaseStatus.Cancelled) return false;

            var hasPayments = await _unitOfWork.Repository<PurchasePayment>()
                .ExistsAsync(p => p.PurchaseID == purchase.PurchaseID);
            if (hasPayments)
                throw new ValidationException(new[] { "A purchase with payments cannot be cancelled." });

            if (purchase.Status == PurchaseStatus.Received)
            {
                var items = (await _unitOfWork.Repository<PurchaseItem>()
                    .FindAsync(i => i.PurchaseID == purchase.PurchaseID)).ToList();

                foreach (var item in items)
                {
                    var material = await _unitOfWork.Repository<Material>().GetByIdAsync(item.MaterialID);
                    if (material == null) throw new NotFoundException(nameof(Material), item.MaterialID);
                    if (material.QtyOnHand < item.Qty)
                        throw new ValidationException(new[]
                        {
                            $"Cannot cancel: stock of '{material.MaterialName}' is already consumed (on hand {material.QtyOnHand}, needed {item.Qty})."
                        });

                    // Reverse the weighted-average cost that was applied when the
                    // purchase was received so the remaining stock keeps its value.
                    var remainingQty = material.QtyOnHand - item.Qty;
                    var remainingValue = (material.QtyOnHand * material.UnitCost) -
                                         (item.Qty * item.UnitCost);
                    if (remainingQty > 0 && remainingValue >= 0)
                        material.UnitCost = remainingValue / remainingQty;

                    material.QtyOnHand = remainingQty;
                    material.UpdatedAt = DateTime.UtcNow;
                    await _unitOfWork.Repository<Material>().UpdateAsync(material);

                    await _unitOfWork.Repository<InventoryMovement>().AddAsync(new InventoryMovement
                    {
                        LabID = purchase.LabID,
                        MaterialID = item.MaterialID,
                        MovementType = MovementType.OUT,
                        Qty = item.Qty,
                        UnitCost = item.UnitCost,
                        MovementDate = DateTime.UtcNow,
                        PurchaseID = purchase.PurchaseID,
                        Reference = purchase.PurchaseNumber,
                        Notes = "Purchase cancellation reversal",
                        CreatedByUserID = request.UserID
                    });
                }
            }

            purchase.Status = PurchaseStatus.Cancelled;
            purchase.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Purchase>().UpdateAsync(purchase);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record AddPurchasePaymentCommandData
    {
        public int PurchaseID { get; set; }
        public int LabID { get; set; }
        public decimal Amount { get; set; }
        public int Method { get; set; } = 1;
        public string? Reference { get; set; }
        public int CashAccountID { get; set; }
        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
        public int? UserID { get; set; }
    }

    public record AddPurchasePaymentCommand(AddPurchasePaymentCommandData Data) : IRequest<int>;

    public class AddPurchasePaymentCommandHandler : IRequestHandler<AddPurchasePaymentCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;

        public AddPurchasePaymentCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<int> Handle(AddPurchasePaymentCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            var purchase = await _unitOfWork.Repository<Purchase>().GetByIdAsync(data.PurchaseID);
            if (purchase == null || purchase.LabID != data.LabID)
                throw new NotFoundException(nameof(Purchase), data.PurchaseID);
            if (purchase.Status != PurchaseStatus.Received)
                throw new ValidationException(new[] { "Payments can only be recorded for received purchases." });
            if (data.Amount <= 0)
                throw new ValidationException(new[] { "Payment amount must be greater than zero." });

            var total = purchase.SubTotal + purchase.TaxAmount;
            var remaining = total - purchase.AmountPaid;
            if (data.Amount > remaining)
                throw new ValidationException(new[] { $"Payment exceeds the remaining balance ({remaining:0.00})." });

            var account = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(data.CashAccountID);
            if (account == null || account.LabID != purchase.LabID)
                throw new NotFoundException(nameof(CashAccount), data.CashAccountID);

            var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(purchase.SupplierID);

            var payment = new PurchasePayment
            {
                PurchaseID = purchase.PurchaseID,
                LabID = purchase.LabID,
                Amount = data.Amount,
                Method = data.Method,
                Reference = data.Reference,
                CashAccountID = data.CashAccountID,
                PaymentDate = data.PaymentDate
            };
            await _unitOfWork.Repository<PurchasePayment>().AddAsync(payment);
            await _unitOfWork.SaveChangesAsync();

            var transaction = new CashTransaction
            {
                LabID = purchase.LabID,
                CashAccountID = data.CashAccountID,
                TransactionDate = data.PaymentDate,
                Direction = CashDirection.Out,
                Amount = data.Amount,
                Category = CashTransactionCategory.PurchasePayment,
                PartyType = PartyType.Supplier,
                PartyID = purchase.SupplierID,
                PartyName = supplier?.SupplierName ?? "",
                Reference = data.Reference ?? purchase.PurchaseNumber,
                Description = $"Payment for purchase {purchase.PurchaseNumber}",
                SourceType = "PurchasePayment",
                SourceID = payment.PurchasePaymentID,
                CreatedByUserID = data.UserID
            };
            await _unitOfWork.Repository<CashTransaction>().AddAsync(transaction);
            await _unitOfWork.SaveChangesAsync();

            payment.CashTransactionID = transaction.CashTransactionID;
            await _unitOfWork.Repository<PurchasePayment>().UpdateAsync(payment);

            purchase.AmountPaid += data.Amount;
            purchase.PaymentStatus = purchase.AmountPaid >= total
                ? PaymentStatus.Paid
                : purchase.AmountPaid > 0 ? PaymentStatus.PartiallyPaid : PaymentStatus.Unpaid;
            purchase.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Purchase>().UpdateAsync(purchase);
            await _unitOfWork.SaveChangesAsync();
            return payment.PurchasePaymentID;
        }
    }

    // ============================ Queries ============================

    public record GetPurchasesQuery(
        int LabID,
        int? SupplierID = null,
        string? Status = null,
        DateTime? From = null,
        DateTime? To = null,
        string? SearchTerm = null,
        int Page = 1,
        int PageSize = 25) : IRequest<IEnumerable<PurchaseListItemDto>>;

    public class GetPurchasesQueryHandler : IRequestHandler<GetPurchasesQuery, IEnumerable<PurchaseListItemDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetPurchasesQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<IEnumerable<PurchaseListItemDto>> Handle(GetPurchasesQuery request, CancellationToken cancellationToken)
        {
            var purchases = await _unitOfWork.Repository<Purchase>()
                .FindAsync(p => p.LabID == request.LabID && !p.IsDeleted);
            var query = purchases.AsQueryable();

            if (request.SupplierID.HasValue)
                query = query.Where(p => p.SupplierID == request.SupplierID.Value);
            if (!string.IsNullOrWhiteSpace(request.Status) &&
                Enum.TryParse<PurchaseStatus>(request.Status, true, out var status))
                query = query.Where(p => p.Status == status);
            if (request.From.HasValue)
                query = query.Where(p => p.PurchaseDate >= request.From.Value);
            if (request.To.HasValue)
                query = query.Where(p => p.PurchaseDate <= request.To.Value.AddDays(1));
            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.ToLowerInvariant();
                query = query.Where(p =>
                    p.PurchaseNumber.ToLowerInvariant().Contains(term) ||
                    (p.InvoiceNumber ?? "").ToLowerInvariant().Contains(term));
            }

            var pageNumber = Math.Max(1, request.Page);
            var pageSize = Math.Clamp(request.PageSize, 1, 200);
            var page = query
                .OrderByDescending(p => p.PurchaseDate)
                .ThenByDescending(p => p.PurchaseID)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var suppliers = (await _unitOfWork.Repository<Supplier>().GetAllAsync())
                .ToDictionary(s => s.SupplierID, s => s.SupplierName);
            var allItems = await _unitOfWork.Repository<PurchaseItem>().GetAllAsync();
            var itemCounts = allItems.GroupBy(i => i.PurchaseID).ToDictionary(g => g.Key, g => g.Count());

            return page.Select(p => new PurchaseListItemDto
            {
                PurchaseID = p.PurchaseID,
                PurchaseNumber = p.PurchaseNumber,
                SupplierID = p.SupplierID,
                SupplierName = suppliers.TryGetValue(p.SupplierID, out var name) ? name : "",
                PurchaseDate = p.PurchaseDate.ToString("yyyy-MM-dd"),
                DueDate = p.DueDate?.ToString("yyyy-MM-dd"),
                InvoiceNumber = p.InvoiceNumber,
                SubTotal = p.SubTotal,
                TaxAmount = p.TaxAmount,
                TotalAmount = p.SubTotal + p.TaxAmount,
                AmountPaid = p.AmountPaid,
                Balance = p.SubTotal + p.TaxAmount - p.AmountPaid,
                PaymentStatus = p.PaymentStatus.ToString(),
                Status = p.Status.ToString(),
                ItemCount = itemCounts.TryGetValue(p.PurchaseID, out var count) ? count : 0
            }).ToList();
        }
    }

    public record GetPurchaseByIdQuery(int PurchaseID, int LabID) : IRequest<PurchaseDetailDto?>;

    public class GetPurchaseByIdQueryHandler : IRequestHandler<GetPurchaseByIdQuery, PurchaseDetailDto?>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetPurchaseByIdQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<PurchaseDetailDto?> Handle(GetPurchaseByIdQuery request, CancellationToken cancellationToken)
        {
            var purchase = await _unitOfWork.Repository<Purchase>().GetByIdAsync(request.PurchaseID);
            if (purchase == null || purchase.LabID != request.LabID) return null;

            var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(purchase.SupplierID);
            var items = await _unitOfWork.Repository<PurchaseItem>().FindAsync(i => i.PurchaseID == purchase.PurchaseID);
            var materials = (await _unitOfWork.Repository<Material>().GetAllAsync())
                .ToDictionary(m => m.MaterialID, m => m);

            return new PurchaseDetailDto
            {
                PurchaseID = purchase.PurchaseID,
                PurchaseNumber = purchase.PurchaseNumber,
                SupplierID = purchase.SupplierID,
                SupplierName = supplier?.SupplierName ?? "",
                PurchaseDate = purchase.PurchaseDate.ToString("yyyy-MM-dd"),
                DueDate = purchase.DueDate?.ToString("yyyy-MM-dd"),
                InvoiceNumber = purchase.InvoiceNumber,
                SubTotal = purchase.SubTotal,
                TaxAmount = purchase.TaxAmount,
                TotalAmount = purchase.SubTotal + purchase.TaxAmount,
                AmountPaid = purchase.AmountPaid,
                Balance = purchase.SubTotal + purchase.TaxAmount - purchase.AmountPaid,
                PaymentStatus = purchase.PaymentStatus.ToString(),
                Status = purchase.Status.ToString(),
                ItemCount = items.Count(),
                Notes = purchase.Notes,
                ReceivedAt = purchase.ReceivedAt?.ToString("yyyy-MM-dd HH:mm"),
                Items = items.Select(i =>
                {
                    materials.TryGetValue(i.MaterialID, out var material);
                    return new PurchaseLineDto
                    {
                        PurchaseItemID = i.PurchaseItemID,
                        MaterialID = i.MaterialID,
                        MaterialName = material?.MaterialName ?? "",
                        Unit = material?.Unit ?? "",
                        Qty = i.Qty,
                        UnitCost = i.UnitCost,
                        LineTotal = i.Qty * i.UnitCost
                    };
                }).ToList()
            };
        }
    }

    public record GetPurchasePaymentsQuery(int PurchaseID, int LabID) : IRequest<IEnumerable<PurchasePaymentDto>>;

    public class GetPurchasePaymentsQueryHandler : IRequestHandler<GetPurchasePaymentsQuery, IEnumerable<PurchasePaymentDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetPurchasePaymentsQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<IEnumerable<PurchasePaymentDto>> Handle(GetPurchasePaymentsQuery request, CancellationToken cancellationToken)
        {
            var purchase = await _unitOfWork.Repository<Purchase>().GetByIdAsync(request.PurchaseID);
            if (purchase == null || purchase.LabID != request.LabID) return Enumerable.Empty<PurchasePaymentDto>();

            var payments = await _unitOfWork.Repository<PurchasePayment>()
                .FindAsync(p => p.PurchaseID == request.PurchaseID);
            var accounts = (await _unitOfWork.Repository<CashAccount>().GetAllAsync())
                .ToDictionary(a => a.CashAccountID, a => a.Name);

            return payments
                .OrderByDescending(p => p.PaymentDate)
                .Select(p => new PurchasePaymentDto
                {
                    PurchasePaymentID = p.PurchasePaymentID,
                    PurchaseID = p.PurchaseID,
                    Amount = p.Amount,
                    Method = p.Method,
                    Reference = p.Reference,
                    CashAccountID = p.CashAccountID,
                    CashAccountName = accounts.TryGetValue(p.CashAccountID, out var name) ? name : "",
                    CashTransactionID = p.CashTransactionID,
                    PaymentDate = p.PaymentDate.ToString("yyyy-MM-dd")
                }).ToList();
        }
    }

    public record DeletePurchasePaymentCommand(
        int PurchasePaymentID, int PurchaseID, int LabID, int? UserID = null) : IRequest<bool>;

    public class DeletePurchasePaymentCommandHandler
        : IRequestHandler<DeletePurchasePaymentCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public DeletePurchasePaymentCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(DeletePurchasePaymentCommand request, CancellationToken cancellationToken)
        {
            var payment = await _unitOfWork.Repository<PurchasePayment>()
                .GetByIdAsync(request.PurchasePaymentID);
            if (payment == null || payment.LabID != request.LabID ||
                payment.PurchaseID != request.PurchaseID)
                throw new NotFoundException(nameof(PurchasePayment), request.PurchasePaymentID);

            var purchase = await _unitOfWork.Repository<Purchase>()
                .GetByIdAsync(payment.PurchaseID);
            if (purchase == null || purchase.LabID != request.LabID)
                throw new NotFoundException(nameof(Purchase), payment.PurchaseID);

            // Posted cash movements are immutable: reverse the original payment.
            var original = payment.CashTransactionID.HasValue
                ? await _unitOfWork.Repository<CashTransaction>().GetByIdAsync(payment.CashTransactionID.Value)
                : null;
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
                    Description = $"Deletion of purchase payment #{payment.PurchasePaymentID}",
                    SourceType = "PurchasePaymentDelete",
                    SourceID = payment.PurchasePaymentID,
                    CreatedByUserID = request.UserID
                });
            }

            purchase.AmountPaid = Math.Max(0, purchase.AmountPaid - payment.Amount);
            var total = purchase.SubTotal + purchase.TaxAmount;
            purchase.PaymentStatus = purchase.AmountPaid <= 0
                ? PaymentStatus.Unpaid
                : purchase.AmountPaid >= total ? PaymentStatus.Paid : PaymentStatus.PartiallyPaid;
            purchase.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Purchase>().UpdateAsync(purchase);

            payment.IsDeleted = true;
            payment.DeletedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<PurchasePayment>().UpdateAsync(payment);

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
