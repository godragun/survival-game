namespace Gamora.LastSignal
{
    /// <summary>
    /// High-level game flow states for LAST SIGNAL.
    /// </summary>
    public enum GameState
    {
        Exploring = 0,
        Paused = 1,
        SignalTransmitting = 2,
        Victory = 3,
        GameOver = 4,
        MiniGame = 5,
        Cinematic = 6
    }
}
