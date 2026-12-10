using Domain.Entities;
using Domain.Enums;
using System.Linq;

namespace Application.Features.Cases
{
    /// <summary>
    /// Derives the case status from its production stages. Kept in one place so
    /// step edit/add/delete/reorder all produce the same status transitions.
    /// </summary>
    public static class CaseStatusCalculator
    {
        public static CaseStatus Calculate(Case caseEntity)
        {
            if (caseEntity.Status is CaseStatus.Delivered or CaseStatus.Cancelled)
                return caseEntity.Status;

            var steps = caseEntity.CaseSteps.ToList();
            if (steps.Count == 0)
                return caseEntity.Status;

            var qcSteps = steps.Where(s => s.StageType?.IsQCStage == true).ToList();
            if (qcSteps.Any(s => s.QCPassed == false))
                return CaseStatus.Rework;

            if (steps.Any(s => s.Status == StepStatus.InProgress))
            {
                return steps.Any(s => s.Status == StepStatus.InProgress && s.StageType?.IsQCStage == true)
                    ? CaseStatus.QC
                    : CaseStatus.InProgress;
            }

            if (steps.All(s => s.Status is StepStatus.Done or StepStatus.Skipped))
            {
                if (qcSteps.Count == 0 || qcSteps.All(s => s.QCPassed == true))
                    return CaseStatus.Ready;
                return CaseStatus.QC;
            }

            if (steps.Any(s => s.Status is StepStatus.Done or StepStatus.Skipped))
                return CaseStatus.InProgress;

            return CaseStatus.Received;
        }
    }
}
