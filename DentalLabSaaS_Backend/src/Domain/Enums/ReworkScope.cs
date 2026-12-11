namespace Domain.Enums
{
    /// <summary>
    /// How far a rework request reaches within the affected case item.
    /// </summary>
    public enum ReworkScope
    {
        /// <summary>The selected stage and every later stage of the same item.</summary>
        SelectedAndLater = 1
    }
}
