using Domain.Entities;
using Domain.Enums;
using System.Linq;

namespace Application.Features.Cases
{
    /// <summary>
    /// Ordering rules for production stages inside a single case item.
    /// A stage may only start once the previous stage of the same item is
    /// Completed or Skipped. The <c>cases.assign</c> permission can override.
    /// </summary>
    public static class CaseStepSequence
    {
        public static CaseStep? GetPreviousStep(Case caseEntity, CaseStep step)
        {
            return caseEntity.CaseSteps
                .Where(s => s.StepID != step.StepID &&
                            s.ItemID == step.ItemID &&
                            s.SortOrder < step.SortOrder)
                .OrderByDescending(s => s.SortOrder)
                .FirstOrDefault();
        }

        public static bool IsPreviousDone(Case caseEntity, CaseStep step)
        {
            var previous = GetPreviousStep(caseEntity, step);
            return previous == null || previous.Status is StepStatus.Done or StepStatus.Skipped;
        }
    }
}
