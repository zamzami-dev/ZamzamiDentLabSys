using Application.Common.Exceptions;
using Application.Common.Pricing;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Pricing
{
    // ---------------------------------------------------------------------
    // Technician pricing policies (سياسات تسعير الفنيين)
    // ---------------------------------------------------------------------

    public record GetPricingPoliciesQuery(
        int LabID,
        int? TechnicianID = null,
        int? ProductCategoryID = null,
        int? ProductID = null,
        int? StageTypeID = null,
        bool IncludeInactive = false) : IRequest<List<TechnicianPricingPolicyDto>>;

    public class GetPricingPoliciesQueryHandler
        : IRequestHandler<GetPricingPoliciesQuery, List<TechnicianPricingPolicyDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetPricingPoliciesQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<TechnicianPricingPolicyDto>> Handle(
            GetPricingPoliciesQuery request, CancellationToken cancellationToken)
        {
            var policies = (await _unitOfWork.Repository<TechnicianPricingPolicy>()
                    .FindAsync(p => p.LabID == request.LabID && !p.IsDeleted))
                .Where(p => request.IncludeInactive || p.IsActive)
                .Where(p => !request.TechnicianID.HasValue || p.TechnicianID == request.TechnicianID)
                .Where(p => !request.ProductCategoryID.HasValue || p.ProductCategoryID == request.ProductCategoryID)
                .Where(p => !request.ProductID.HasValue || p.ProductID == request.ProductID)
                .Where(p => !request.StageTypeID.HasValue || p.StageTypeID == request.StageTypeID)
                .ToList();

            var technicianIds = policies.Where(p => p.TechnicianID.HasValue)
                .Select(p => p.TechnicianID!.Value).Distinct().ToList();
            var categoryIds = policies.Where(p => p.ProductCategoryID.HasValue)
                .Select(p => p.ProductCategoryID!.Value).Distinct().ToList();
            var productIds = policies.Where(p => p.ProductID.HasValue)
                .Select(p => p.ProductID!.Value).Distinct().ToList();
            var stageIds = policies.Select(p => p.StageTypeID).Distinct().ToList();

            var technicians = technicianIds.Count == 0
                ? new Dictionary<int, Technician>()
                : (await _unitOfWork.Repository<Technician>()
                    .FindAsync(t => technicianIds.Contains(t.TechnicianID)))
                    .ToDictionary(t => t.TechnicianID);
            var categories = categoryIds.Count == 0
                ? new Dictionary<int, ProductCategory>()
                : (await _unitOfWork.Repository<ProductCategory>()
                    .FindAsync(c => categoryIds.Contains(c.CategoryID)))
                    .ToDictionary(c => c.CategoryID);
            var products = productIds.Count == 0
                ? new Dictionary<int, Product>()
                : (await _unitOfWork.Repository<Product>()
                    .FindAsync(p => productIds.Contains(p.ProductID)))
                    .ToDictionary(p => p.ProductID);
            var stages = stageIds.Count == 0
                ? new Dictionary<int, WorkStageType>()
                : (await _unitOfWork.Repository<WorkStageType>()
                    .FindAsync(s => stageIds.Contains(s.StageTypeID)))
                    .ToDictionary(s => s.StageTypeID);

            return policies
                .OrderByDescending(PriorityOf)
                .ThenBy(p => p.StageType?.StageName ?? string.Empty)
                .Select(p =>
                {
                    technicians.TryGetValue(p.TechnicianID ?? 0, out var technician);
                    categories.TryGetValue(p.ProductCategoryID ?? 0, out var category);
                    products.TryGetValue(p.ProductID ?? 0, out var product);
                    stages.TryGetValue(p.StageTypeID, out var stage);

                    return new TechnicianPricingPolicyDto
                    {
                        PolicyID = p.PolicyID,
                        TechnicianID = p.TechnicianID,
                        TechnicianName = technician == null
                            ? null
                            : $"{technician.FirstName} {technician.LastName}".Trim(),
                        ProductCategoryID = p.ProductCategoryID,
                        ProductCategoryName = category?.CategoryName,
                        ProductID = p.ProductID,
                        ProductName = product?.ProductName,
                        StageTypeID = p.StageTypeID,
                        StageName = stage?.StageName ?? string.Empty,
                        WageType = p.WageType.ToString(),
                        Unit = p.Unit.ToString(),
                        Basis = p.Basis.ToString(),
                        Rate = p.Rate,
                        EffectiveFrom = p.EffectiveFrom,
                        EffectiveTo = p.EffectiveTo,
                        IsActive = p.IsActive,
                        Notes = p.Notes,
                        Priority = PriorityOf(p)
                    };
                })
                .ToList();
        }

        private static int PriorityOf(TechnicianPricingPolicy policy)
        {
            if (policy.TechnicianID.HasValue && policy.ProductID.HasValue) return 6;
            if (policy.TechnicianID.HasValue && policy.ProductCategoryID.HasValue) return 5;
            if (policy.TechnicianID.HasValue) return 4;
            if (policy.ProductID.HasValue) return 3;
            if (policy.ProductCategoryID.HasValue) return 2;
            return 1;
        }
    }

    public record CreatePricingPolicyCommand(TechnicianPricingPolicyPayload Data) : IRequest<int>;

    public class CreatePricingPolicyCommandHandler : IRequestHandler<CreatePricingPolicyCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreatePricingPolicyCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreatePricingPolicyCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            await PricingPolicyValidator.ValidateAsync(_unitOfWork, labId, request.Data, null);

            var entity = new TechnicianPricingPolicy { LabID = labId };
            PricingPolicyValidator.Apply(entity, request.Data);

            await _unitOfWork.Repository<TechnicianPricingPolicy>().AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();
            return entity.PolicyID;
        }
    }

    public record UpdatePricingPolicyCommand(int PolicyID, TechnicianPricingPolicyPayload Data) : IRequest<bool>;

    public class UpdatePricingPolicyCommandHandler : IRequestHandler<UpdatePricingPolicyCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdatePricingPolicyCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdatePricingPolicyCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var entity = await _unitOfWork.Repository<TechnicianPricingPolicy>()
                .GetByIdAsync(request.PolicyID);
            if (entity == null || entity.IsDeleted || entity.LabID != labId)
                throw new NotFoundException(nameof(TechnicianPricingPolicy), request.PolicyID);

            await PricingPolicyValidator.ValidateAsync(_unitOfWork, labId, request.Data, request.PolicyID);
            PricingPolicyValidator.Apply(entity, request.Data);

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeletePricingPolicyCommand(int PolicyID) : IRequest<bool>;

    public class DeletePricingPolicyCommandHandler : IRequestHandler<DeletePricingPolicyCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public DeletePricingPolicyCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(DeletePricingPolicyCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var entity = await _unitOfWork.Repository<TechnicianPricingPolicy>()
                .GetByIdAsync(request.PolicyID);
            if (entity == null || entity.IsDeleted || entity.LabID != labId)
                throw new NotFoundException(nameof(TechnicianPricingPolicy), request.PolicyID);

            entity.IsDeleted = true;
            entity.IsActive = false;
            entity.DeletedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    internal static class PricingPolicyValidator
    {
        public static async Task ValidateAsync(
            IUnitOfWork unitOfWork,
            int labId,
            TechnicianPricingPolicyPayload data,
            int? excludePolicyId)
        {
            var failures = new List<string>();

            if (data.StageTypeID <= 0)
                failures.Add("Workflow stage is required.");

            if (data.WageType == WageType.Percentage && (data.Rate < 0 || data.Rate > 100))
                failures.Add("Percentage wage rate must be between 0 and 100.");
            if (data.WageType == WageType.FixedAmount && data.Rate < 0)
                failures.Add("Fixed wage amount cannot be negative.");

            if (data.EffectiveFrom.HasValue && data.EffectiveTo.HasValue &&
                data.EffectiveTo.Value < data.EffectiveFrom.Value)
                failures.Add("Effective end date cannot be before the start date.");

            if (data.TechnicianID.HasValue)
            {
                var technician = await unitOfWork.Repository<Technician>()
                    .GetByIdAsync(data.TechnicianID.Value);
                if (technician == null || technician.IsDeleted || technician.LabID != labId)
                    failures.Add("Technician does not belong to this lab.");
            }

            if (data.ProductID.HasValue && data.ProductCategoryID.HasValue)
                failures.Add("Select either a product or a product category, not both.");

            if (data.ProductID.HasValue)
            {
                var product = await unitOfWork.Repository<Product>()
                    .GetByIdAsync(data.ProductID.Value);
                if (product == null || product.IsDeleted ||
                    (product.LabID.HasValue && product.LabID.Value != labId))
                    failures.Add("Product does not belong to this lab.");
            }

            if (data.ProductCategoryID.HasValue)
            {
                var category = await unitOfWork.Repository<ProductCategory>()
                    .GetByIdAsync(data.ProductCategoryID.Value);
                if (category == null ||
                    (category.LabID.HasValue && category.LabID.Value != labId))
                    failures.Add("Product category does not belong to this lab.");
            }

            if (data.StageTypeID > 0)
            {
                var stage = await unitOfWork.Repository<WorkStageType>()
                    .GetByIdAsync(data.StageTypeID);
                if (stage == null || stage.LabID != labId)
                    failures.Add("Workflow stage does not belong to this lab.");
            }

            if (failures.Count == 0)
            {
                var overlapping = (await unitOfWork.Repository<TechnicianPricingPolicy>()
                        .FindAsync(p => p.LabID == labId && !p.IsDeleted &&
                                        p.TechnicianID == data.TechnicianID &&
                                        p.ProductID == data.ProductID &&
                                        p.ProductCategoryID == data.ProductCategoryID &&
                                        p.StageTypeID == data.StageTypeID &&
                                        (excludePolicyId == null || p.PolicyID != excludePolicyId.Value)))
                    .Any(p => Overlaps(p, data));
                if (overlapping)
                    failures.Add("An overlapping policy already exists for the same technician, product scope and stage.");
            }

            if (failures.Count > 0)
                throw new ValidationException(failures);
        }

        public static void Apply(TechnicianPricingPolicy entity, TechnicianPricingPolicyPayload data)
        {
            entity.TechnicianID = data.TechnicianID;
            entity.ProductCategoryID = data.ProductCategoryID;
            entity.ProductID = data.ProductID;
            entity.StageTypeID = data.StageTypeID;
            entity.WageType = data.WageType;
            entity.Unit = data.Unit;
            entity.Basis = data.Basis;
            entity.Rate = data.Rate;
            entity.EffectiveFrom = data.EffectiveFrom;
            entity.EffectiveTo = data.EffectiveTo;
            entity.IsActive = data.IsActive;
            entity.Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();
        }

        private static bool Overlaps(TechnicianPricingPolicy existing, TechnicianPricingPolicyPayload data)
        {
            var existingFrom = existing.EffectiveFrom;
            var existingTo = existing.EffectiveTo;
            var newFrom = data.EffectiveFrom;
            var newTo = data.EffectiveTo;

            var startsBeforeExistingEnds = !existingTo.HasValue || !newFrom.HasValue || newFrom <= existingTo;
            var newEndsAfterExistingStarts = !newTo.HasValue || !existingFrom.HasValue || existingFrom <= newTo;
            return startsBeforeExistingEnds && newEndsAfterExistingStarts;
        }
    }

    // ---------------------------------------------------------------------
    // Preview + case wage summary
    // ---------------------------------------------------------------------

    public record GetPricingPreviewQuery(PricingPreviewRequest Request) : IRequest<PricingPreviewDto>;

    public class GetPricingPreviewQueryHandler : IRequestHandler<GetPricingPreviewQuery, PricingPreviewDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly ITechnicianPricingService _pricing;

        public GetPricingPreviewQueryHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            ITechnicianPricingService pricing)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _pricing = pricing;
        }

        public async Task<PricingPreviewDto> Handle(
            GetPricingPreviewQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Request;

            var caseEntity = await _unitOfWork.Cases.GetWithDetailsAsync(data.CaseID);
            if (caseEntity == null || caseEntity.IsDeleted || caseEntity.LabID != labId)
                throw new NotFoundException(nameof(Case), data.CaseID);

            if (data.CaseItemID.HasValue &&
                !caseEntity.CaseItems.Any(i => i.ItemID == data.CaseItemID.Value))
                throw new NotFoundException(nameof(CaseItem), data.CaseItemID.Value);

            var technician = await _unitOfWork.Repository<Technician>()
                .GetByIdAsync(data.TechnicianID);
            if (technician == null || technician.IsDeleted || technician.LabID != labId)
                throw new NotFoundException(nameof(Technician), data.TechnicianID);

            var stage = await _unitOfWork.Repository<WorkStageType>()
                .GetByIdAsync(data.StageTypeID);
            if (stage == null || stage.LabID != labId)
                throw new NotFoundException(nameof(WorkStageType), data.StageTypeID);

            var step = new CaseStep
            {
                CaseID = caseEntity.CaseID,
                ItemID = data.CaseItemID,
                StageTypeID = data.StageTypeID,
                TechnicianID = data.TechnicianID,
                StageType = stage
            };

            var calculation = await _pricing.CalculateAsync(
                labId,
                caseEntity,
                step,
                data.TechnicianID,
                data.IsRework,
                data.FaultSide,
                data.ReworkFactor,
                null,
                cancellationToken);

            return new PricingPreviewDto
            {
                PolicyID = calculation.Policy?.PolicyID,
                PolicyLevel = PolicyLevel(calculation.Policy),
                CaseItemID = calculation.ItemID,
                ProductName = calculation.ProductName,
                ProductCategoryName = calculation.ProductCategoryName,
                WageType = calculation.WageType.ToString(),
                Unit = calculation.Unit.ToString(),
                Basis = calculation.Basis.ToString(),
                BaseAmount = calculation.BaseAmount,
                Quantity = calculation.Quantity,
                Rate = calculation.Rate,
                CalculatedAmount = calculation.CalculatedAmount,
                ReworkFactor = calculation.ReworkFactor,
                FinalAmount = calculation.FinalAmount,
                AlreadyAllocated = calculation.AlreadyAllocated,
                CaseCap = calculation.CaseCap
            };
        }

        private static string PolicyLevel(TechnicianPricingPolicy? policy)
        {
            if (policy == null) return "None";
            if (policy.TechnicianID.HasValue && policy.ProductID.HasValue) return "Technician+Product+Stage";
            if (policy.TechnicianID.HasValue && policy.ProductCategoryID.HasValue) return "Technician+Category+Stage";
            if (policy.TechnicianID.HasValue) return "Technician+Stage";
            if (policy.ProductID.HasValue) return "Product+Stage";
            if (policy.ProductCategoryID.HasValue) return "Category+Stage";
            return "StageDefault";
        }
    }

    public record GetCaseWageSummaryQuery(int CaseID) : IRequest<CaseWageSummaryDto>;

    public class GetCaseWageSummaryQueryHandler
        : IRequestHandler<GetCaseWageSummaryQuery, CaseWageSummaryDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetCaseWageSummaryQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<CaseWageSummaryDto> Handle(
            GetCaseWageSummaryQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var caseEntity = await _unitOfWork.Cases.GetWithDetailsAsync(request.CaseID);
            if (caseEntity == null || caseEntity.IsDeleted || caseEntity.LabID != labId)
                throw new NotFoundException(nameof(Case), request.CaseID);

            var logs = caseEntity.StageLogs
                .Where(l => l.AccrualStatus != WageAccrualStatus.Reversed)
                .OrderBy(l => l.StageLogID)
                .ToList();

            return new CaseWageSummaryDto
            {
                CaseID = caseEntity.CaseID,
                CaseCap = caseEntity.TechnicianWageCap,
                PendingTotal = logs.Where(l => l.AccrualStatus == WageAccrualStatus.Pending)
                    .Sum(l => l.FinalAmount),
                AccruedTotal = logs.Where(l => l.AccrualStatus == WageAccrualStatus.Accrued)
                    .Sum(l => l.FinalAmount),
                GrandTotal = logs.Sum(l => l.FinalAmount),
                Logs = logs.Select(l => new CaseStageLogDto
                {
                    StageLogID = l.StageLogID,
                    CaseStepID = l.CaseStepID,
                    StageTypeID = l.StageTypeID,
                    StageName = l.StageType?.StageName ?? string.Empty,
                    TechnicianID = l.TechnicianID,
                    TechnicianName = $"{l.Technician?.FirstName} {l.Technician?.LastName}".Trim(),
                    CaseTypeID = l.CaseTypeID,
                    CaseItemID = l.CaseItemID,
                    ProductName = l.CaseItem?.Product?.ProductName,
                    PolicyID = l.PolicyID,
                    WageType = l.WageType.ToString(),
                    Unit = l.Unit.ToString(),
                    Basis = l.Basis.ToString(),
                    BaseAmount = l.BaseAmount,
                    Quantity = l.Quantity,
                    Rate = l.Rate,
                    CalculatedAmount = l.CalculatedAmount,
                    IsRework = l.IsRework,
                    FaultSide = l.FaultSide?.ToString(),
                    ReworkFactor = l.ReworkFactor,
                    FinalAmount = l.FinalAmount,
                    AccrualStatus = l.AccrualStatus.ToString(),
                    AccruedAt = l.AccruedAt
                }).ToList()
            };
        }
    }
}
