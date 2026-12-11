namespace Domain.Enums
{
    /// <summary>
    /// Lifecycle of the case-level dentist trial.
    /// </summary>
    public enum TrialStatus
    {
        NotRequired = 0,
        Pending = 1,
        ReadyForTrial = 2,
        SentForTrial = 3,
        Approved = 4,
        ChangesRequested = 5
    }
}
