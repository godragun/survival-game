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
        private Vector3 startLocalScale;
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
                startLocalScale = transform.localScale;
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
            float pulse = 1f + 0.055f * Mathf.Sin(Time.time * (bobSpeed * 1.4f));
            transform.localScale = startLocalScale * pulse;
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
            else
            {
                ProceduralVfxFactory.SpawnPickupSparkle(transform.position, GetAccentColor(itemId));
            }
        }

        private static Color GetAccentColor(ItemId id)
        {
            switch (id)
            {
                case ItemId.Fuse: return new Color(1f, 0.72f, 0.22f, 0.95f);
                case ItemId.PowerCell: return new Color(0.25f, 0.92f, 1f, 0.95f);
                case ItemId.RadioModule: return new Color(0.30f, 1f, 0.62f, 0.95f);
                case ItemId.Medkit: return new Color(0.32f, 1f, 0.55f, 0.95f);
                case ItemId.Wood: return new Color(0.92f, 0.68f, 0.35f, 0.95f);
                case ItemId.Mango: return new Color(1f, 0.65f, 0.12f, 0.95f);
                default: return new Color(1f, 0.92f, 0.45f, 0.95f);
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
                case ItemId.RawFish: return "Raw Fish";
                case ItemId.CookedFish: return "Cooked Fish";
                case ItemId.IronOre: return "Iron Ore";
                case ItemId.IronCoreOre: return "Iron Ore Core";
                case ItemId.IronIngot: return "Iron Ingot";
                case ItemId.RawMeat: return "Raw Meat";
                case ItemId.CookedMeat: return "Cooked Meat";
                case ItemId.LeatherPelt: return "Leather Pelt";
                case ItemId.Coin: return "Gold Coins";
                case ItemId.Mango: return "Mango";
                case ItemId.ScrapMetal: return "Scrap Metal";
                case ItemId.CobaltOre: return "Cobalt Ore";
                case ItemId.Emerald: return "Emerald";
                case ItemId.WeaponBarrel: return "Weapon Barrel";
                case ItemId.TriggerAssembly: return "Trigger Assembly";
                case ItemId.WeaponFrame: return "Weapon Frame";
                case ItemId.IronRidgeRifle: return "Iron Ridge Dragon Slayer";
                case ItemId.TacticalPistol: return "Tactical Sidearm Pistol";
                case ItemId.PumpShotgun: return "Quarantine Pump Shotgun";
                case ItemId.AssaultRifle: return "Iron Ridge Assault Rifle";
                case ItemId.RifleAmmo: return "Firearm Ammunition";
                case ItemId.Egg: return "Fresh Egg";
                case ItemId.AncientSignalCore: return "Ancient Signal Rod (Relic)";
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
