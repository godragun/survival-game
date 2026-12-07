using UnityEngine;
using UnityEngine.Events;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Generic interactable for quick testing (switches, signs, locked doors, etc.).
    /// Wire OnInteracted in the Inspector to call other components without writing new code.
    /// </summary>
    public class SimpleInteractable : MonoBehaviour, IInteractable
    {
        [Header("Prompt")]
        [SerializeField] private string prompt = "Interact [E]";

        [Header("Rules")]
        [SerializeField] private bool isInteractable = true;
        [SerializeField] private bool interactOnlyOnce = false;

        [Header("Events")]
        [SerializeField] private UnityEvent onInteracted;

        private bool used;

        public string InteractionPrompt => prompt;

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (!isInteractable)
            {
                return false;
            }

            if (interactOnlyOnce && used)
            {
                return false;
            }

            return true;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor))
            {
                return;
            }

            used = true;
            onInteracted?.Invoke();
            Debug.Log($"[SimpleInteractable] Interacted with '{name}'.");
        }

        public void SetInteractable(bool value)
        {
            isInteractable = value;
        }
    }
}
