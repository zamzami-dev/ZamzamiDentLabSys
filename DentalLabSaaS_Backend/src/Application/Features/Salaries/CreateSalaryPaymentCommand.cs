using Application.Common.Exceptions;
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
        public SalaryPaymentType PaymentType { get; set; } = SalaryPaymentType.BaseSalary;
        public int PeriodYear { get; set; }
        public int PeriodMonth { get; set; }
        public decimal BasicSalary { get; set; }
        public decimal Allowances { get; set; }
        public decimal Deductions { get; set; }
        public decimal NetAmount { get; set; }
        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
        public decimal CashAccountID { get; set; }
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

            var salaryPayment = new SalaryPayment
            {
                LabID = data.LabID,
                EmployeeID = data.EmployeeID,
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

            // Create corresponding cash transaction
            var cashAccount = await _unitOfWork.Repository<CashAccount>().GetByIdAsync((int)data.CashAccountID);
            if (cashAccount != null)
            {
                var transaction = new CashTransaction
                {
                    LabID = data.LabID,
                    CashAccountID = (int)data.CashAccountID,
                    TransactionDate = data.PaymentDate,
                    Direction = CashDirection.Out,
                    Amount = data.NetAmount,
                    Category = CashTransactionCategory.Salary,
                    PartyType = PartyType.Employee,
                    PartyID = data.EmployeeID,
                    PartyName = $"Employee {data.EmployeeID}",
                    Reference = $"Salary {data.PeriodYear}/{data.PeriodMonth:D2}",
                    Description = "Salary payment",
                    SourceType = "SalaryPayment",
                    SourceID = salaryPayment.SalaryPaymentID,
                    CreatedByUserID = 1 // TODO: Get from current user
                };

                await _unitOfWork.Repository<CashTransaction>().AddAsync(transaction);
                await _unitOfWork.SaveChangesAsync();
            }

            return salaryPayment.SalaryPaymentID;
        }
    }
}