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

        [Header("Feedback (optional)")]
        [SerializeField] private AudioSource collectAudio;
        [SerializeField] private GameObject collectVfxPrefab;

        private bool collected;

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

            // Already owned: still allow interact only if duplicates are permitted.
            if (canCollectOnlyOnce && interactor.Inventory.HasItem(itemId))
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

            if (collectVfxPrefab != null)
            {
                Instantiate(collectVfxPrefab, transform.position, Quaternion.identity);
            }
        }

        private static string FormatItemName(ItemId id)
        {
            switch (id)
            {
                case ItemId.RadioModule: return "Radio Module";
                case ItemId.PowerCell: return "Power Cell";
                case ItemId.Fuse: return "Fuse";
                case ItemId.CableConnector: return "Cable Connector";
                case ItemId.Keycard: return "Keycard";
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
