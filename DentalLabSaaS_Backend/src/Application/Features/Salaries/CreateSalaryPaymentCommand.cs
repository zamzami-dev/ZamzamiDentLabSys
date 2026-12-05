using Application.Common.Exceptions;
using Application.Common.Services;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Salaries.Commands
{
    public record CreateSalaryPaymentCommandData
    {
        public int LabID { get; set; }
        public int EmployeeID { get; set; }
        public EmployeeType EmployeeType { get; set; } = EmployeeType.Technician;
        public SalaryPaymentType PaymentType { get; set; } = SalaryPaymentType.BaseSalary;
        public int PeriodYear { get; set; }
        public int PeriodMonth { get; set; }
        public decimal BasicSalary { get; set; }
        public decimal Allowances { get; set; }
        public decimal Deductions { get; set; }
        public decimal NetAmount { get; set; }
        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
        public int CashAccountID { get; set; }
        public string? Notes { get; set; }
    }

    public record CreateSalaryPaymentCommand(CreateSalaryPaymentCommandData Data) : IRequest<int>;

    public class CreateSalaryPaymentCommandHandler : IRequestHandler<CreateSalaryPaymentCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CreateSalaryPaymentCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<int> Handle(CreateSalaryPaymentCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;

            var lab = await _unitOfWork.Repository<Lab>().GetByIdAsync(data.LabID);
            if (lab == null) throw new NotFoundException(nameof(Lab), data.LabID);

            if (data.NetAmount <= 0)
                throw new ValidationException(new[] { "Net salary amount must be greater than zero." });

            var duplicate = await _unitOfWork.Repository<SalaryPayment>().ExistsAsync(s =>
                s.LabID == data.LabID &&
                s.EmployeeID == data.EmployeeID &&
                s.EmployeeType == data.EmployeeType &&
                s.PeriodYear == data.PeriodYear &&
                s.PeriodMonth == data.PeriodMonth &&
                s.PaymentType == data.PaymentType &&
                s.Status != SalaryPaymentStatus.Cancelled);
            if (duplicate)
                throw new ValidationException(new[] { "A salary payment already exists for this employee, period and type." });

            var salaryPayment = new SalaryPayment
            {
                LabID = data.LabID,
                SalaryNumber = await DocumentNumberGenerator.NextAsync(
                    _unitOfWork, data.LabID,
                    $"Salary-{data.PeriodMonth:00}",
                    $"SAL-{data.PeriodYear}-{data.PeriodMonth:00}",
                    data.PeriodYear),
                EmployeeID = data.EmployeeID,
                EmployeeType = data.EmployeeType,
                PaymentType = data.PaymentType,
                PeriodYear = data.PeriodYear,
                PeriodMonth = data.PeriodMonth,
                BasicSalary = data.BasicSalary,
                Allowances = data.Allowances,
                Deductions = data.Deductions,
                NetAmount = data.NetAmount,
                PaymentDate = data.PaymentDate,
                Status = SalaryPaymentStatus.Pending,
                CashAccountID = data.CashAccountID,
                Notes = data.Notes
            };

            await _unitOfWork.Repository<SalaryPayment>().AddAsync(salaryPayment);
            await _unitOfWork.SaveChangesAsync();

            return salaryPayment.SalaryPaymentID;
        }
    }
}