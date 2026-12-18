using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Raycasts from the camera (or a custom origin) to find IInteractable targets.
    /// Shows a prompt via events and fires Interact() on key press (default: E).
    /// Attach to the Player root or a child object.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Usually the FPS camera. If empty, Camera.main is used at runtime.")]
        [SerializeField] private Transform rayOrigin;

        [Tooltip("Optional inventory used by collectibles / puzzles. Auto-found on this object if empty.")]
        [SerializeField] private InventorySystem inventory;

        [Header("Raycast")]
        [SerializeField] private float interactRange = 3f;
        [SerializeField] private LayerMask interactLayers = ~0;
        [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Collide;

        [Header("Input")]
        [SerializeField] private KeyCode interactKey = KeyCode.E;

        [Header("Debug")]
        [SerializeField] private bool drawDebugRay = true;

        private IInteractable currentTarget;
        private string currentPrompt = string.Empty;

        /// <summary>True while a valid interactable is under the crosshair.</summary>
        public bool HasTarget => currentTarget != null;

        /// <summary>Current HUD prompt text (empty when nothing is interactable).</summary>
        public string CurrentPrompt => currentPrompt;

        public InventorySystem Inventory => inventory;

        /// <summary>Args: prompt text. Empty string means hide the prompt.</summary>
        public event System.Action<string> OnPromptChanged;

        private void Awake()
        {
            if (inventory == null)
            {
                inventory = GetComponent<InventorySystem>();
                if (inventory == null)
                {
                    inventory = GetComponentInParent<InventorySystem>();
                }
            }

            if (rayOrigin == null && Camera.main != null)
            {
                rayOrigin = Camera.main.transform;
            }
        }

        private void Update()
        {
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsGameplayInputAllowed)
            {
                ClearTarget();
                return;
            }

            ScanForTarget();

            if (currentTarget != null && Input.GetKeyDown(interactKey))
            {
                TryInteract();
            }
        }

        private void ScanForTarget()
        {
            if (rayOrigin == null)
            {
                if (Camera.main != null)
                {
                    rayOrigin = Camera.main.transform;
                }
                else
                {
                    ClearTarget();
                    return;
                }
            }

            IInteractable found = null;

            if (Physics.Raycast(
                    rayOrigin.position,
                    rayOrigin.forward,
                    out RaycastHit hit,
                    interactRange,
                    interactLayers,
                    triggerInteraction))
            {
                found = hit.collider.GetComponentInParent<IInteractable>();

                if (found != null && !found.CanInteract(this))
                {
                    found = null;
                }
            }

            if (drawDebugRay)
            {
                Debug.DrawRay(rayOrigin.position, rayOrigin.forward * interactRange, found != null ? Color.green : Color.red);
            }

            SetTarget(found);
        }

        private void SetTarget(IInteractable next)
        {
            if (ReferenceEquals(currentTarget, next))
            {
                // Prompt text might change dynamically (e.g. radio state).
                if (next != null)
                {
                    string prompt = next.InteractionPrompt ?? string.Empty;
                    if (prompt != currentPrompt)
                    {
                        currentPrompt = prompt;
                        OnPromptChanged?.Invoke(currentPrompt);
                    }
                }

                return;
            }

            currentTarget = next;
            currentPrompt = next != null ? (next.InteractionPrompt ?? string.Empty) : string.Empty;
            OnPromptChanged?.Invoke(currentPrompt);
        }

        private void ClearTarget()
        {
            if (currentTarget == null && string.IsNullOrEmpty(currentPrompt))
            {
                return;
            }

            currentTarget = null;
            currentPrompt = string.Empty;
            OnPromptChanged?.Invoke(currentPrompt);
        }

        private void TryInteract()
        {
            if (currentTarget == null)
            {
                return;
            }

            if (!currentTarget.CanInteract(this))
            {
                ClearTarget();
                return;
            }

            currentTarget.Interact(this);
        }

        private void OnDisable()
        {
            ClearTarget();
        }
    }
}
