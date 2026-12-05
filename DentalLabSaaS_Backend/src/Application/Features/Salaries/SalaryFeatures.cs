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

namespace Application.Features.Salaries.Commands
{
    /// <summary>
    /// Creates one pending base-salary record per active employee for the requested month.
    /// Generation is idempotent: employees who already have a non-cancelled base-salary
    /// record for that period are skipped.
    /// </summary>
    public record GenerateSalariesCommand(int LabID, int Year, int Month, int? UserID = null) : IRequest<int>;

    public class GenerateSalariesCommandHandler : IRequestHandler<GenerateSalariesCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GenerateSalariesCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<int> Handle(GenerateSalariesCommand request, CancellationToken cancellationToken)
        {
            if (request.Year < 2000 || request.Year > 2100)
                throw new ValidationException(new[] { "The salary year is out of range." });
            if (request.Month < 1 || request.Month > 12)
                throw new ValidationException(new[] { "The salary month must be between 1 and 12." });

            var lab = await _unitOfWork.Repository<Lab>().GetByIdAsync(request.LabID);
            if (lab == null) throw new NotFoundException(nameof(Lab), request.LabID);

            var accounts = (await _unitOfWork.Repository<CashAccount>()
                .FindAsync(a => a.LabID == request.LabID && a.IsActive && !a.IsDeleted)).ToList();
            if (accounts.Count == 0)
                throw new ValidationException(new[] { "Add a cash account before generating salaries." });

            var defaultAccountID = (accounts.FirstOrDefault(a => a.Type == CashAccountType.Cash) ?? accounts[0])
                .CashAccountID;

            var technicians = (await _unitOfWork.Repository<Technician>()
                .FindAsync(t => t.LabID == request.LabID && !t.IsDeleted && t.IsActive && t.MonthlySalary > 0))
                .ToList();
            var users = (await _unitOfWork.Repository<User>()
                .FindAsync(u => u.LabID == request.LabID && !u.IsDeleted && u.IsActive && u.MonthlySalary > 0))
                .Where(u => !(u.LinkedEntityType == "Technician" && u.LinkedEntityID.HasValue))
                .ToList();

            var existing = (await _unitOfWork.Repository<SalaryPayment>()
                .FindAsync(s => s.LabID == request.LabID &&
                                s.PeriodYear == request.Year &&
                                s.PeriodMonth == request.Month &&
                                s.PaymentType == SalaryPaymentType.BaseSalary &&
                                s.Status != SalaryPaymentStatus.Cancelled))
                .Select(s => (s.EmployeeType, s.EmployeeID))
                .ToHashSet();

            var toCreate = new List<(EmployeeType Type, int Id, decimal Salary)>();

            foreach (var technician in technicians)
            {
                if (!existing.Add((EmployeeType.Technician, technician.TechnicianID))) continue;
                toCreate.Add((EmployeeType.Technician, technician.TechnicianID, technician.MonthlySalary));
            }

            foreach (var user in users)
            {
                if (!existing.Add((EmployeeType.User, user.Id))) continue;
                toCreate.Add((EmployeeType.User, user.Id, user.MonthlySalary));
            }

            var created = toCreate.Count;
            if (created == 0) return 0;

            // Reserve the whole block up front: rows added to the change tracker are not
            // visible to the number generator's FindAsync until SaveChanges runs.
            var firstNumber = await DocumentNumberGenerator.ReserveAsync(
                _unitOfWork, request.LabID,
                $"Salary-{request.Month:00}", request.Year, created);
            var prefix = $"SAL-{request.Year}-{request.Month:00}";

            var periodDate = new DateTime(request.Year, request.Month, 1);
            var repository = _unitOfWork.Repository<SalaryPayment>();

            for (var index = 0; index < toCreate.Count; index++)
            {
                var employee = toCreate[index];
                await repository.AddAsync(new SalaryPayment
                {
                    LabID = request.LabID,
                    SalaryNumber = DocumentNumberGenerator.Format(prefix, firstNumber + index),
                    EmployeeID = employee.Id,
                    EmployeeType = employee.Type,
                    PaymentType = SalaryPaymentType.BaseSalary,
                    PeriodYear = request.Year,
                    PeriodMonth = request.Month,
                    BasicSalary = employee.Salary,
                    Allowances = 0,
                    Deductions = 0,
                    NetAmount = employee.Salary,
                    PaymentDate = periodDate,
                    Status = SalaryPaymentStatus.Pending,
                    CashAccountID = defaultAccountID,
                    Notes = $"Generated for {request.Month:00}/{request.Year}"
                });
            }

            await _unitOfWork.SaveChangesAsync();
            return created;
        }
    }

    public record GetSalaryEmployeesQuery(int LabID) : IRequest<List<SalaryEmployeeDto>>;

    public class GetSalaryEmployeesQueryHandler : IRequestHandler<GetSalaryEmployeesQuery, List<SalaryEmployeeDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetSalaryEmployeesQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<List<SalaryEmployeeDto>> Handle(GetSalaryEmployeesQuery request, CancellationToken cancellationToken)
        {
            var technicians = await _unitOfWork.Repository<Technician>()
                .FindAsync(t => t.LabID == request.LabID && !t.IsDeleted);
            var users = (await _unitOfWork.Repository<User>()
                .FindAsync(u => u.LabID == request.LabID && !u.IsDeleted))
                .Where(u => !(u.LinkedEntityType == "Technician" && u.LinkedEntityID.HasValue));

            var result = technicians
                .Select(t => new SalaryEmployeeDto
                {
                    EmployeeType = EmployeeType.Technician,
                    EmployeeID = t.TechnicianID,
                    EmployeeName = $"{t.FirstName} {t.LastName}".Trim(),
                    MonthlySalary = t.MonthlySalary,
                    IsActive = t.IsActive
                })
                .Concat(users.Select(u => new SalaryEmployeeDto
                {
                    EmployeeType = EmployeeType.User,
                    EmployeeID = u.Id,
                    EmployeeName = string.IsNullOrWhiteSpace(u.FullName)
                        ? u.UserName ?? $"User {u.Id}"
                        : u.FullName,
                    MonthlySalary = u.MonthlySalary,
                    IsActive = u.IsActive
                }))
                .OrderBy(e => e.EmployeeName)
                .ToList();

            return result;
        }
    }
}
