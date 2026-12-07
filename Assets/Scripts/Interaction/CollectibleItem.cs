using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// World pickup that implements IInteractable. Place on RadioModule / PowerCell / Fuse props
    /// (or inside Wooden Crates that reveal this object when opened).
    /// Requires a Collider on this object or a child so PlayerInteractor can raycast it.
    /// </summary>
    public class CollectibleItem : MonoBehaviour, IInteractable
    {
        [Header("Item")]
        [SerializeField] private ItemId itemId = ItemId.RadioModule;
        [SerializeField] private string promptOverride = "";

        [Header("Behaviour")]
        [SerializeField] private bool destroyOnCollect = true;
        [SerializeField] private bool disableCollidersOnCollect = true;
        [SerializeField] private bool canCollectOnlyOnce = true;

        [Header("Visual Bob & Spin")]
        [SerializeField] private bool animateIdle = true;
        [SerializeField] private float spinSpeed = 48f;
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobSpeed = 2.4f;

        [Header("Feedback (optional)")]
        [SerializeField] private AudioSource collectAudio;
        [SerializeField] private GameObject collectVfxPrefab;

        private bool collected;
        private Vector3 startLocalPos;
        private bool hasStartPos;

        public ItemId ItemId => itemId;

        public string InteractionPrompt
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(promptOverride))
                {
                    return promptOverride;
                }

                return $"Pick up {FormatItemName(itemId)} [E]";
            }
        }

        private void OnEnable()
        {
            if (!hasStartPos)
            {
                startLocalPos = transform.localPosition;
                hasStartPos = true;
            }
        }

        private void Update()
        {
            if (!animateIdle || collected)
            {
                return;
            }

            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            float yOffset = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.localPosition = startLocalPos + Vector3.up * yOffset;
        }

        public void Configure(ItemId id)
        {
            itemId = id;
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (collected && canCollectOnlyOnce)
            {
                return false;
            }

            if (interactor == null || interactor.Inventory == null)
            {
                return false;
            }

            if (canCollectOnlyOnce && !InventorySystem.IsStackable(itemId) && interactor.Inventory.HasItem(itemId))
            {
                return false;
            }

            return itemId != ItemId.None;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor))
            {
                return;
            }

            bool added = interactor.Inventory.AddItem(itemId);
            if (!added && canCollectOnlyOnce)
            {
                return;
            }

            collected = true;
            PlayFeedback();

            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            tracker?.NotifyItemCollected(itemId, interactor.Inventory);

            if (disableCollidersOnCollect)
            {
                Collider[] cols = GetComponentsInChildren<Collider>();
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] != null)
                    {
                        cols[i].enabled = false;
                    }
                }
            }

            if (destroyOnCollect)
            {
                Destroy(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void PlayFeedback()
        {
            if (collectAudio != null)
            {
                collectAudio.Play();
            }
            else
            {
                ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.75f);
            }

            if (collectVfxPrefab != null)
            {
                Instantiate(collectVfxPrefab, transform.position, Quaternion.identity);
            }
        }

        public static string FormatItemName(ItemId id)
        {
            switch (id)
            {
                case ItemId.RadioModule: return "Radio Module";
                case ItemId.PowerCell: return "Power Cell";
                case ItemId.Fuse: return "Fuse";
                case ItemId.CableConnector: return "Cable Connector";
                case ItemId.Keycard: return "Keycard";
                case ItemId.Wood: return "Wood";
                case ItemId.Medkit: return "Medkit";
                default: return id.ToString();
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (itemId == ItemId.None)
            {
                Debug.LogWarning($"[CollectibleItem] '{name}' has ItemId.None — set a real item in the Inspector.");
            }
        }
#endif
    }
}
