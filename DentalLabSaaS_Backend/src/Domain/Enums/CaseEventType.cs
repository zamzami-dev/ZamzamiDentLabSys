namespace Domain.Enums
{
    /// <summary>
    /// Timeline event recorded on a case for assignment, production, QC,
    /// rework and trial transitions.
    /// </summary>
    public enum CaseEventType
    {
        Created = 1,
        Assigned = 2,
        Claimed = 3,
        Started = 4,
        Paused = 5,
        Completed = 6,
        Skipped = 7,
        Reopened = 8,
        QcPassed = 9,
        QcFailed = 10,
        ReworkRequested = 11,
        ReworkApproved = 12,
        ReworkRejected = 13,
        TrialSent = 14,
        TrialApproved = 15,
        TrialChangesRequested = 16
    }
}
