using Application.Common.Invoicing;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Invoices.Commands
{
    public record CreateInvoiceCommand(CreateInvoiceCommandData Data) : IRequest<int>;

    public class CreateInvoiceCommandData
    {
        public int ClinicID { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? PeriodStart { get; set; }
        public DateTime? PeriodEnd { get; set; }
        public decimal DiscountAmount { get; set; } = 0;
        public decimal TaxAmount { get; set; } = 0;
        public string? Notes { get; set; }
        public System.Collections.Generic.List<CreateInvoiceLineCommand> Lines { get; set; } = new();
    }

    public class CreateInvoiceCommandHandler : IRequestHandler<CreateInvoiceCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public CreateInvoiceCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<int> Handle(CreateInvoiceCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new Application.Common.Exceptions.ForbiddenAccessException();
            var data = request.Data;

            var clinic = await _unitOfWork.Repository<Clinic>().GetByIdAsync(data.ClinicID);
            if (clinic == null || clinic.IsDeleted || clinic.LabID != labId)
                throw new Application.Common.Exceptions.NotFoundException(nameof(Clinic), data.ClinicID);

            foreach (var line in data.Lines.Where(l => l.CaseID.HasValue))
            {
                var @case = await _unitOfWork.Repository<Case>().GetByIdAsync(line.CaseID!.Value);
                if (@case == null || @case.IsDeleted || @case.LabID != labId)
                    throw new Application.Common.Exceptions.NotFoundException(nameof(Case), line.CaseID!.Value);
            }

            // Generate invoice number
            var year = _dateTime.Now.Year;
            var month = _dateTime.Now.Month;
            var count = await _unitOfWork.Invoices.CountAsync(i => i.LabID == labId && i.InvoiceDate.Year == year && i.InvoiceDate.Month == month) + 1;
            var invoiceNumber = $"INV-{year}{month:D2}-{count:D4}";

            var invoice = new Invoice
            {
                LabID = labId,
                ClinicID = data.ClinicID,
                InvoiceNumber = invoiceNumber,
                DueDate = data.DueDate,
                PeriodStart = data.PeriodStart,
                PeriodEnd = data.PeriodEnd,
                DiscountAmount = data.DiscountAmount,
                TaxAmount = data.TaxAmount,
                Notes = data.Notes,
                CreatedByUserID = _currentUser.UserId,
                InvoiceDate = _dateTime.Now
            };

            foreach (var line in data.Lines)
            {
                invoice.InvoiceLines.Add(new InvoiceLine
                {
                    CaseID = line.CaseID,
                    ItemID = line.ItemID,
                    Description = line.Description,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    DiscountPct = line.DiscountPct,
                    LineTotal = line.Quantity * line.UnitPrice * (1 - line.DiscountPct / 100m)
                });
            }

            invoice.SubTotal = invoice.InvoiceLines.Sum(l => l.LineTotal);
            await _unitOfWork.Invoices.AddAsync(invoice);
            await _unitOfWork.SaveChangesAsync();

            await ClinicBalanceCalculator.RecalculateAsync(_unitOfWork, invoice.ClinicID);
            await _unitOfWork.SaveChangesAsync();

            return invoice.InvoiceID;
        }
    }
}