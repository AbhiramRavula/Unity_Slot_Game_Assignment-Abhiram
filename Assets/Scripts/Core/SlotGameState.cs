namespace SlotGame.Core
{
    /// <summary>
    /// High-level state machine states for the slot machine lifecycle.
    /// </summary>
    public enum SlotGameState
    {
        Idle,
        Spinning,
        Stopping,
        Respinning,
        Celebrating
    }
}
