namespace Gamora.LastSignal
{
    /// <summary>
    /// Anything the player can press [E] on (crates, radio, cable nodes, switches, etc.).
    /// Implement on a MonoBehaviour that lives on the interactive object (or its root).
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Short prompt shown in the HUD, e.g. "Open Crate" or "Inspect Radio".</summary>
        string InteractionPrompt { get; }

        /// <summary>Return false to hide the prompt / block interaction (wrong state, missing power, etc.).</summary>
        bool CanInteract(PlayerInteractor interactor);

        /// <summary>Called once when the player presses the interact key while looking at / near this object.</summary>
        void Interact(PlayerInteractor interactor);
    }
}
