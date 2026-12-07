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
        decimal? CaseCap,
        int? ItemID = null,
        string? ProductName = null,
        int? ProductCategoryID = null,
        string? ProductCategoryName = null);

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
    /// محرك تسعير الفنيين على مستوى بند المنتج وفق أولوية:
    /// (فني + منتج + مرحلة) ← (فني + تصنيف + مرحلة) ← (فني + مرحلة)
    /// ← (منتج + مرحلة) ← (تصنيف + مرحلة) ← (سياسة المرحلة الافتراضية).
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
            var (policy, item) = await ResolvePolicyAsync(labId, caseEntity, step, technicianId);
            if (policy == null)
            {
                return new PricingCalculation(
                    null, WageType.FixedAmount, PricingUnit.PerCase, PricingBasis.ListPrice,
                    0, 1, 0, 0, 1, 0, 0, caseEntity.TechnicianWageCap,
                    item?.ItemID, item?.Product?.ProductName,
                    item?.Product?.CategoryID, item?.Product?.Category?.CategoryName);
            }

            var baseAmount = policy.Basis == PricingBasis.ListPrice
                ? GetListPrice(caseEntity, item)
                : await GetNetInvoiceAmountAsync(caseEntity, item);

            var quantity = policy.Unit == PricingUnit.PerTooth
                ? Math.Max(1, CountTeeth(item))
                : 1m;

            decimal calculated;
            if (policy.WageType == WageType.Percentage)
            {
                // النسبة تُحسب على وعاء بند المنتج؛ وحدة القياس تحدد توزيعها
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
                cap,
                item?.ItemID,
                item?.Product?.ProductName,
                item?.Product?.CategoryID,
                item?.Product?.Category?.CategoryName);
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

        private async Task<(TechnicianPricingPolicy? Policy, CaseItem? Item)> ResolvePolicyAsync(
            int labId, Case caseEntity, CaseStep step, int technicianId)
        {
            var item = ResolveItem(caseEntity, step);
            var productId = item?.ProductID;
            var categoryId = item?.Product?.CategoryID;

            var now = DateTime.UtcNow;
            var candidates = (await _unitOfWork.Repository<TechnicianPricingPolicy>()
                .FindAsync(p => p.LabID == labId &&
                                p.StageTypeID == step.StageTypeID &&
                                p.IsActive && !p.IsDeleted &&
                                (p.EffectiveFrom == null || p.EffectiveFrom <= now) &&
                                (p.EffectiveTo == null || p.EffectiveTo >= now) &&
                                (p.TechnicianID == null || p.TechnicianID == technicianId) &&
                                (p.ProductID == null || (productId.HasValue && p.ProductID == productId)) &&
                                (p.ProductCategoryID == null ||
                                 (categoryId.HasValue && p.ProductCategoryID == categoryId))))
                .ToList();

            var best = candidates
                .OrderByDescending(p => Score(p))
                .ThenByDescending(p => p.EffectiveFrom ?? DateTime.MinValue)
                .ThenByDescending(p => p.PolicyID)
                .FirstOrDefault();

            return (best, item);
        }

        /// <summary>
        /// النقاط من الأخص إلى الأعم:
        /// فني+منتج (12)، فني+تصنيف (10)، فني (8)، منتج (4)، تصنيف (2)، افتراضي (0).
        /// </summary>
        private static int Score(TechnicianPricingPolicy policy)
        {
            var score = policy.TechnicianID.HasValue ? 8 : 0;
            if (policy.ProductID.HasValue) score += 4;
            else if (policy.ProductCategoryID.HasValue) score += 2;
            return score;
        }

        private static CaseItem? ResolveItem(Case caseEntity, CaseStep step)
        {
            if (step.ItemID.HasValue)
            {
                var byId = caseEntity.CaseItems.FirstOrDefault(i => i.ItemID == step.ItemID.Value);
                if (byId != null) return byId;
            }

            if (step.CaseItem != null)
                return step.CaseItem;

            // حالة أحادية المنتج: يمكن نسب المرحلة إلى بندها الوحيد.
            return caseEntity.CaseItems.Count == 1
                ? caseEntity.CaseItems.First()
                : null;
        }

        private static decimal GetListPrice(Case caseEntity, CaseItem? item)
        {
            if (item != null) return item.LineTotal;
            if (caseEntity.TotalPrice > 0) return caseEntity.TotalPrice;
            return caseEntity.CaseItems.Sum(i => i.LineTotal);
        }

        private async Task<decimal> GetNetInvoiceAmountAsync(Case caseEntity, CaseItem? item)
        {
            var lines = (await _unitOfWork.Repository<InvoiceLine>()
                .FindAsync(l => l.CaseID == caseEntity.CaseID)).ToList();

            if (lines.Count == 0)
                return GetListPrice(caseEntity, item);

            var invoiceIds = lines.Select(l => l.InvoiceID).Where(id => id.HasValue)
                .Select(id => id!.Value).Distinct().ToList();
            var invoices = (await _unitOfWork.Repository<Invoice>()
                .FindAsync(i => invoiceIds.Contains(i.InvoiceID)))
                .ToDictionary(i => i.InvoiceID);

            decimal NetOf(InvoiceLine line)
            {
                var lineTotal = line.LineTotal;
                if (line.InvoiceID.HasValue && invoices.TryGetValue(line.InvoiceID.Value, out var invoice) &&
                    invoice.SubTotal > 0)
                {
                    lineTotal = lineTotal * (invoice.SubTotal - invoice.DiscountAmount) / invoice.SubTotal;
                }
                return lineTotal;
            }

            if (item != null)
            {
                var itemLines = lines.Where(l => l.ItemID == item.ItemID).ToList();
                if (itemLines.Count > 0)
                    return Math.Max(0, Math.Round(itemLines.Sum(NetOf), 2, MidpointRounding.AwayFromZero));

                // لا يوجد بند فاتورة مخصص لهذا المنتج: توزيع نسبي حسب قيمة البنود.
                var listTotal = caseEntity.CaseItems.Sum(i => i.LineTotal);
                if (listTotal <= 0) return GetListPrice(caseEntity, item);
                var netCase = Math.Max(0, Math.Round(lines.Sum(NetOf), 2, MidpointRounding.AwayFromZero));
                return Math.Round(netCase * item.LineTotal / listTotal, 2, MidpointRounding.AwayFromZero);
            }

            return Math.Max(0, Math.Round(lines.Sum(NetOf), 2, MidpointRounding.AwayFromZero));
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

        internal static int CountTeeth(CaseItem? item)
        {
            if (item == null) return 1;

            var teeth = ParseToothNumbers(item.ToothNumbers).Distinct().Count();
            if (teeth > 0) return teeth;

            // إذا لم تُسجّل أرقام أسنان نستخدم عدد الوحدات كتقدير.
            return Math.Max(1, (int)item.Quantity);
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
