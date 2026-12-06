using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Common.Pricing
{
    public sealed record PricingCalculation(
        TechnicianPricingPolicy? Policy,
        WageType WageType,
        PricingUnit Unit,
        PricingBasis Basis,
        decimal BaseAmount,
        decimal Quantity,
        decimal Rate,
        decimal CalculatedAmount,
        decimal ReworkFactor,
        decimal FinalAmount,
        decimal AlreadyAllocated,
        decimal? CaseCap);

    public interface ITechnicianPricingService
    {
        Task<PricingCalculation> CalculateAsync(
            int labId,
            Case caseEntity,
            CaseStep step,
            int technicianId,
            bool isRework = false,
            FaultSide? faultSide = null,
            decimal? reworkFactorOverride = null,
            int? excludeLogId = null,
            CancellationToken cancellationToken = default);

        Task<decimal> GetCaseWageTotalAsync(int labId, int caseId, int? excludeLogId = null);
        Task<int> AccrueCaseWagesAsync(int labId, int caseId);
    }

    /// <summary>
    /// محرك تسعير الفنيين وفق أولوية:
    /// (فني + نوع تركيبة + مرحلة) ← (فني + مرحلة) ← (سياسة المرحلة الافتراضية).
    /// </summary>
    public class TechnicianPricingService : ITechnicianPricingService
    {
        private readonly IUnitOfWork _unitOfWork;

        public TechnicianPricingService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<PricingCalculation> CalculateAsync(
            int labId,
            Case caseEntity,
            CaseStep step,
            int technicianId,
            bool isRework = false,
            FaultSide? faultSide = null,
            decimal? reworkFactorOverride = null,
            int? excludeLogId = null,
            CancellationToken cancellationToken = default)
        {
            var policy = await ResolvePolicyAsync(labId, caseEntity, step, technicianId);
            if (policy == null)
            {
                return new PricingCalculation(
                    null, WageType.FixedAmount, PricingUnit.PerCase, PricingBasis.ListPrice,
                    0, 1, 0, 0, 1, 0, 0, caseEntity.TechnicianWageCap);
            }

            var baseAmount = policy.Basis == PricingBasis.ListPrice
                ? GetListPrice(caseEntity)
                : await GetNetInvoiceAmountAsync(caseEntity);

            var quantity = policy.Unit == PricingUnit.PerTooth
                ? Math.Max(1, CountTeeth(caseEntity))
                : 1m;

            decimal calculated;
            if (policy.WageType == WageType.Percentage)
            {
                // النسبة تُحسب على وعاء الحالة كاملًا؛ وحدة القياس تحدد توزيعها
                // على الأسنان لكنها لا تضاعف الإجمالي.
                calculated = baseAmount * policy.Rate / 100m;
            }
            else
            {
                calculated = policy.Unit == PricingUnit.PerTooth
                    ? policy.Rate * quantity
                    : policy.Rate;
            }
            calculated = Math.Round(calculated, 2, MidpointRounding.AwayFromZero);

            var factor = ResolveReworkFactor(isRework, faultSide, reworkFactorOverride);
            var finalAmount = Math.Round(calculated * factor, 2, MidpointRounding.AwayFromZero);

            var alreadyAllocated = await GetCaseWageTotalAsync(labId, caseEntity.CaseID, excludeLogId);
            var cap = caseEntity.TechnicianWageCap;
            if (cap.HasValue)
            {
                var remaining = cap.Value - alreadyAllocated;
                finalAmount = remaining <= 0
                    ? 0
                    : Math.Min(finalAmount, Math.Round(remaining, 2, MidpointRounding.AwayFromZero));
            }

            return new PricingCalculation(
                policy,
                policy.WageType,
                policy.Unit,
                policy.Basis,
                Math.Round(baseAmount, 2),
                quantity,
                policy.Rate,
                calculated,
                factor,
                finalAmount,
                alreadyAllocated,
                cap);
        }

        public async Task<decimal> GetCaseWageTotalAsync(int labId, int caseId, int? excludeLogId = null)
        {
            var logs = await _unitOfWork.Repository<CaseStageLog>()
                .FindAsync(l => l.LabID == labId && l.CaseID == caseId &&
                                l.AccrualStatus != WageAccrualStatus.Reversed &&
                                (excludeLogId == null || l.StageLogID != excludeLogId.Value));
            return Math.Round(logs.Sum(l => l.FinalAmount), 2);
        }

        public async Task<int> AccrueCaseWagesAsync(int labId, int caseId)
        {
            var logs = (await _unitOfWork.Repository<CaseStageLog>()
                .FindAsync(l => l.LabID == labId && l.CaseID == caseId &&
                                l.AccrualStatus == WageAccrualStatus.Pending)).ToList();

            var now = DateTime.UtcNow;
            foreach (var log in logs)
            {
                log.AccrualStatus = WageAccrualStatus.Accrued;
                log.AccruedAt = now;
            }

            return logs.Count;
        }

        private async Task<TechnicianPricingPolicy?> ResolvePolicyAsync(
            int labId, Case caseEntity, CaseStep step, int technicianId)
        {
            var now = DateTime.UtcNow;
            var candidates = (await _unitOfWork.Repository<TechnicianPricingPolicy>()
                .FindAsync(p => p.LabID == labId &&
                                p.StageTypeID == step.StageTypeID &&
                                p.IsActive && !p.IsDeleted &&
                                (p.EffectiveFrom == null || p.EffectiveFrom <= now) &&
                                (p.EffectiveTo == null || p.EffectiveTo >= now) &&
                                (p.TechnicianID == null || p.TechnicianID == technicianId) &&
                                (p.CaseTypeID == null || p.CaseTypeID == caseEntity.CaseTypeID)))
                .ToList();

            // Priority 1: technician + case type + stage.
            if (caseEntity.CaseTypeID.HasValue)
            {
                var exact = candidates.FirstOrDefault(p =>
                    p.TechnicianID == technicianId && p.CaseTypeID == caseEntity.CaseTypeID);
                if (exact != null) return exact;
            }

            // Priority 2: technician + stage.
            var technicianDefault = candidates.FirstOrDefault(p =>
                p.TechnicianID == technicianId && p.CaseTypeID == null);
            if (technicianDefault != null) return technicianDefault;

            // Priority 3: stage default.
            return candidates.FirstOrDefault(p =>
                p.TechnicianID == null && p.CaseTypeID == null);
        }

        private static decimal GetListPrice(Case caseEntity)
        {
            if (caseEntity.TotalPrice > 0) return caseEntity.TotalPrice;
            return caseEntity.CaseItems.Sum(i => i.LineTotal);
        }

        private async Task<decimal> GetNetInvoiceAmountAsync(Case caseEntity)
        {
            var lines = (await _unitOfWork.Repository<InvoiceLine>()
                .FindAsync(l => l.CaseID == caseEntity.CaseID)).ToList();

            if (lines.Count == 0)
                return GetListPrice(caseEntity);

            var invoiceIds = lines.Select(l => l.InvoiceID).Where(id => id.HasValue)
                .Select(id => id!.Value).Distinct().ToList();
            var invoices = (await _unitOfWork.Repository<Invoice>()
                .FindAsync(i => invoiceIds.Contains(i.InvoiceID)))
                .ToDictionary(i => i.InvoiceID);

            decimal net = 0;
            foreach (var line in lines)
            {
                var lineTotal = line.LineTotal;
                if (line.InvoiceID.HasValue && invoices.TryGetValue(line.InvoiceID.Value, out var invoice) &&
                    invoice.SubTotal > 0)
                {
                    lineTotal = lineTotal * (invoice.SubTotal - invoice.DiscountAmount) / invoice.SubTotal;
                }
                net += lineTotal;
            }

            return Math.Max(0, Math.Round(net, 2, MidpointRounding.AwayFromZero));
        }

        private static decimal ResolveReworkFactor(
            bool isRework, FaultSide? faultSide, decimal? overrideFactor)
        {
            if (!isRework) return 1m;
            if (overrideFactor.HasValue)
                return Math.Clamp(overrideFactor.Value, 0m, 1m);

            // خطأ الفني/المعمل = صفر، خطأ الطبيب/العيادة = أجر كامل.
            return faultSide switch
            {
                FaultSide.Lab => 0m,
                FaultSide.Clinic => 1m,
                FaultSide.Patient => 1m,
                _ => 0.5m
            };
        }

        internal static int CountTeeth(Case caseEntity)
        {
            var numbers = new HashSet<int>();
            foreach (var item in caseEntity.CaseItems)
            {
                foreach (var tooth in ParseToothNumbers(item.ToothNumbers))
                    numbers.Add(tooth);
            }

            // إذا لم تُسجّل أرقام أسنان نستخدم كمية البنود كتقدير.
            if (numbers.Count == 0)
                return Math.Max(1, caseEntity.CaseItems.Sum(i => (int)i.Quantity));

            return Math.Max(1, numbers.Count);
        }

        private static IEnumerable<int> ParseToothNumbers(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) yield break;

            var normalized = value
                .Replace('،', ',')
                .Replace(' ', ',')
                .Replace('–', '-')
                .Replace('—', '-');

            foreach (Match match in Regex.Matches(normalized, @"(\d+)\s*-\s*(\d+)|(\d+)"))
            {
                if (match.Groups[3].Success)
                {
                    if (int.TryParse(match.Groups[3].Value, NumberStyles.Integer,
                            CultureInfo.InvariantCulture, out var single))
                        yield return single;
                }
                else if (int.TryParse(match.Groups[1].Value, out var from) &&
                         int.TryParse(match.Groups[2].Value, out var to) && from <= to && to - from <= 32)
                {
                    for (var n = from; n <= to; n++) yield return n;
                }
            }
        }
    }
}
