using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Raycast interaction with E / F (and Left-Click for breaking Wooden Crates).
    /// Supports Input System and legacy input.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform rayOrigin;
        [SerializeField] private InventorySystem inventory;

        [Header("Raycast")]
        [SerializeField] private float interactRange = 5.2f;
        [SerializeField] private float assistRadius = 0.16f;
        [SerializeField] private LayerMask interactLayers = ~0;
        [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Collide;

        [Header("Debug")]
        [SerializeField] private bool drawDebugRay = true;

        private IInteractable currentTarget;
        private string currentPrompt = string.Empty;

        public bool HasTarget => currentTarget != null;
        public string CurrentPrompt => currentPrompt;
        public InventorySystem Inventory => inventory;
        public event System.Action<string> OnPromptChanged;

        private void Awake()
        {
            if (inventory == null)
            {
                inventory = GetComponent<InventorySystem>() ?? GetComponentInParent<InventorySystem>();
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

            if (currentTarget != null)
            {
                bool ePressed = ReadInteractPressed();
                bool atkPressed = ReadAttackPressed();
                bool canSwingHit = currentTarget is WoodenCrateInteractable ||
                                   currentTarget is IronOreNode ||
                                   currentTarget is MangoTreeInteractable ||
                                   (currentTarget is ChoppableTree && HasSwordEquipped());
                if (ePressed || (atkPressed && canSwingHit))
                {
                    TryInteract();
                }
            }
        }

        private bool HasSwordEquipped()
        {
            SurvivalSwordController sword = GetComponentInChildren<SurvivalSwordController>(true);
            return sword == null || sword.HasSword;
        }

        private static bool ReadInteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null &&
                (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame))
            {
                return true;
            }
#endif
            return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F);
        }

        private static bool ReadAttackPressed()
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                return false;
            }

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                return true;
            }
#endif
            return Input.GetMouseButtonDown(0);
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
            if (Physics.Raycast(rayOrigin.position, rayOrigin.forward, out RaycastHit hit, interactRange, interactLayers, triggerInteraction))
            {
                found = hit.collider.GetComponentInParent<IInteractable>();
                if (found != null && !found.CanInteract(this))
                {
                    found = null;
                }
            }

            // Assist sphere-cast so small cable nodes or dropped pickups are easy to target.
            if (found == null && assistRadius > 0.01f &&
                Physics.SphereCast(rayOrigin.position, assistRadius, rayOrigin.forward, out RaycastHit sphereHit, interactRange, interactLayers, triggerInteraction))
            {
                found = sphereHit.collider.GetComponentInParent<IInteractable>();
                if (found != null && !found.CanInteract(this))
                {
                    found = null;
                }
            }

            // Nearby rideable boat assist (no need to aim perfectly at the hull)
            if (found == null)
            {
                IslandBoatController nearBoat = FindNearbyBoat(transform.position, 5.5f);
                if (nearBoat != null && nearBoat.CanInteract(this))
                {
                    found = nearBoat;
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
            if (currentTarget == null || !currentTarget.CanInteract(this))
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

        private static IslandBoatController FindNearbyBoat(Vector3 origin, float radius)
        {
            Collider[] cols = Physics.OverlapSphere(origin, radius, ~0, QueryTriggerInteraction.Collide);
            IslandBoatController best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] == null) continue;
                IslandBoatController boat = cols[i].GetComponentInParent<IslandBoatController>();
                if (boat == null || boat.IsOccupied) continue;
                float d = (boat.transform.position - origin).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = boat;
                }
            }

            return best;
        }
    }
}
