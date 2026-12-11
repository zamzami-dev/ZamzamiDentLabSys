namespace Domain.Enums
{
    /// <summary>
    /// Position of a production stage relative to the dentist trial.
    /// PostTrial stages may only start after the trial is approved.
    /// </summary>
    public enum StagePhase
    {
        Any = 0,
        PreTrial = 1,
        PostTrial = 2
    }
}
