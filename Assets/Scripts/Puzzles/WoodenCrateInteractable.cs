using System.Collections.Generic;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Physical multi-tier breakable supply crate:
    /// - 5 visual & loot categories (Ordinary Wooden, Military, Electrical, Medical, Rare).
    /// - Durability hits from Sword, Pickaxe, Rifle, or [E] pry with impact flash, fragments & weighted loot drops.
    /// </summary>
    public class WoodenCrateInteractable : MonoBehaviour, IInteractable
    {
        [Header("Prompt & Tier")]
        [SerializeField] private CrateCategory category = CrateCategory.OrdinaryWooden;
        [SerializeField] private string closedPrompt = "Break / Pry Crate [Click / E]";
        [SerializeField] private string lockedPrompt = "Unlock Military Cache Relay [E]";
        [SerializeField] private string openedPrompt = "Empty Crate";
        [SerializeField] private int maxDurability = 2;

        [Header("Contents")]
        [SerializeField] private ItemId containedItem = ItemId.Fuse;
        [SerializeField] private CollectibleItem worldItemToEnable;
        [SerializeField] private bool grantItemDirectly = false;
        [SerializeField] private int bonusWood = 0;
        [SerializeField] private int bonusMedkits = 0;
        [SerializeField] private bool requireLockMiniGame = false;

        [Header("Visual")]
        [SerializeField] private GameObject intactVisual;
        [SerializeField] private GameObject lidObject;
        [SerializeField] private Vector3 openedLidLocalEuler = new Vector3(-110f, 0f, 0f);
        [SerializeField] private bool breakOpenVisually = true;
        [SerializeField] private bool disableAfterOpen = true;

        private bool opened;
        private int currentDurability;
        private int lastHitFrame = -1;
        private Vector3 baseScale = Vector3.one;
        private float shakeTimer;

        public bool IsOpened => opened;
        public ItemId ContainedItem => containedItem;
        public CrateCategory Category => category;

        public string InteractionPrompt
        {
            get
            {
                if (opened) return openedPrompt;
                if (requireLockMiniGame) return lockedPrompt;
                string tier = category switch
                {
                    CrateCategory.MilitarySupply => "Military Crate",
                    CrateCategory.ElectricalComponent => "Electrical Crate",
                    CrateCategory.Medical => "Medical Crate",
                    CrateCategory.RareLoot => "Rare Supply Crate",
                    _ => "Wooden Crate"
                };
                return $"Break {tier} [Click / E] ({currentDurability}/{maxDurability})";
            }
        }

        private void Awake()
        {
            currentDurability = Mathf.Max(1, maxDurability);
            baseScale = transform.localScale;
            ApplyCategoryTint();
        }

        private void Update()
        {
            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                float s = Mathf.Sin(Time.time * 55f) * 0.04f * Mathf.Clamp01(shakeTimer / 0.16f);
                transform.localScale = baseScale + new Vector3(s, -s * 0.5f, s);
                if (shakeTimer <= 0f) transform.localScale = baseScale;
            }
        }

        public void Configure(ItemId item, CollectibleItem revealItem, GameObject visualRoot, bool directGrant = false, int woodBonus = 0, int medkitBonus = 0, bool lockedMiniGame = false)
        {
            containedItem = item;
            worldItemToEnable = revealItem;
            intactVisual = visualRoot;
            grantItemDirectly = directGrant;
            bonusWood = Mathf.Max(0, woodBonus);
            bonusMedkits = Mathf.Max(0, medkitBonus);
            requireLockMiniGame = lockedMiniGame;

            if (item == ItemId.Fuse || item == ItemId.PowerCell || item == ItemId.RadioModule || item == ItemId.CableConnector)
            {
                category = CrateCategory.ElectricalComponent;
            }
            else if (medkitBonus >= 2 || item == ItemId.Medkit)
            {
                category = CrateCategory.Medical;
            }
            else if (lockedMiniGame)
            {
                category = CrateCategory.RareLoot;
            }

            maxDurability = category == CrateCategory.RareLoot ? 3 : 2;
            currentDurability = maxDurability;
            ApplyCategoryTint();
        }

        public void SetCategory(CrateCategory nextCategory)
        {
            category = nextCategory;
            maxDurability = category switch
            {
                CrateCategory.MilitarySupply => 3,
                CrateCategory.RareLoot => 3,
                _ => 2
            };
            currentDurability = maxDurability;
            ApplyCategoryTint();
        }

        public void AddBonusLoot(int woodExtra, int medkitExtra)
        {
            bonusWood += Mathf.Max(0, woodExtra);
            bonusMedkits += Mathf.Max(0, medkitExtra);
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return !opened && interactor != null;
        }

        public void TakeWeaponDamage(int hitPower, PlayerInteractor interactor)
        {
            if (opened) return;
            if (requireLockMiniGame && interactor != null)
            {
                Interact(interactor);
                return;
            }
            ApplyCrateHit(Mathf.Max(1, hitPower), interactor);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;

            if (requireLockMiniGame)
            {
                MiniGameOverlayController overlay = MiniGameOverlayController.EnsureOnCanvas(null);
                if (overlay != null)
                {
                    overlay.OpenRelayCircuit(
                        "MILITARY SUPPLY LOCK — MATCH VOLTAGE",
                        onCompleted: () => OpenCrateNow(interactor),
                        onCancelled: () =>
                        {
                            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                                "Supply crate remains locked. Press [E] to retry breaker alignment.", 2.4f);
                        });
                    return;
                }
            }

            SurvivalSwordController sword = interactor.GetComponentInChildren<SurvivalSwordController>();
            int hitPower = sword != null && sword.IsPickaxeEquipped ? 2 : 1;
            ApplyCrateHit(hitPower, interactor);
        }

        private void ApplyCrateHit(int hitPower, PlayerInteractor interactor)
        {
            if (opened || lastHitFrame == Time.frameCount) return;
            lastHitFrame = Time.frameCount;

            currentDurability = Mathf.Max(0, currentDurability - hitPower);
            shakeTimer = 0.16f;

            bool metallic = category == CrateCategory.MilitarySupply || category == CrateCategory.ElectricalComponent || category == CrateCategory.RareLoot;
            if (metallic)
            {
                ProceduralSfx.PlayAtPoint("anvil", transform.position, 0.52f);
                ProceduralVfxFactory.SpawnMiningSparks(transform.position + Vector3.up * 0.45f, GetCategoryAccentColor());
            }
            else
            {
                ProceduralSfx.PlayAtPoint("crate_break", transform.position, 0.55f);
                ProceduralVfxFactory.SpawnWoodDustBurst(transform.position + Vector3.up * 0.4f);
            }

            if (currentDurability > 0)
            {
                FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: false);
                return;
            }

            OpenCrateNow(interactor);
        }

        private void OpenCrateNow(PlayerInteractor interactor)
        {
            if (opened || interactor == null) return;

            opened = true;
            ProceduralSfx.PlayAtPoint("crate_break", transform.position, 0.85f);
            ProceduralVfxFactory.SpawnWoodDustBurst(transform.position + Vector3.up * 0.45f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 0.65f, GetCategoryAccentColor());
            FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: true);
            FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-1.2f, Random.Range(-0.8f, 0.8f), 0.9f);
            GameStateManager.Instance?.TriggerHitstop(0.028f);

            if (lidObject != null)
            {
                lidObject.transform.localRotation = Quaternion.Euler(openedLidLocalEuler);
            }

            if (breakOpenVisually)
            {
                if (intactVisual != null)
                {
                    float oldMinY = GetWorldMinY(intactVisual);
                    intactVisual.transform.localScale = new Vector3(
                        intactVisual.transform.localScale.x * 1.06f,
                        intactVisual.transform.localScale.y * 0.34f,
                        intactVisual.transform.localScale.z * 1.06f);
                    float newMinY = GetWorldMinY(intactVisual);
                    intactVisual.transform.position += new Vector3(0f, oldMinY - newMinY, 0f);
                }

                SpawnSplinterBurst();
            }

            if (worldItemToEnable != null)
            {
                worldItemToEnable.gameObject.SetActive(true);
            }

            if (grantItemDirectly && interactor.Inventory != null && containedItem != ItemId.None)
            {
                interactor.Inventory.AddItem(containedItem);
            }

            var lootSummary = new System.Text.StringBuilder();
            if (interactor.Inventory != null)
            {
                if (bonusWood > 0)
                {
                    interactor.Inventory.AddItemAmount(ItemId.Wood, bonusWood);
                    lootSummary.Append($"+{bonusWood} Wood ");
                }
                if (bonusMedkits > 0)
                {
                    interactor.Inventory.AddItemAmount(ItemId.Medkit, bonusMedkits);
                    lootSummary.Append($"+{bonusMedkits} Medkit ");
                }

                List<(ItemId item, int count)> bonusDrops = LootDropController.RollCategoryLoot(category, interactor.Inventory);
                for (int i = 0; i < bonusDrops.Count; i++)
                {
                    var d = bonusDrops[i];
                    interactor.Inventory.AddItemAmount(d.item, d.count);
                    lootSummary.Append($"+{d.count} {CollectibleItem.FormatItemName(d.item)} ");
                }
            }

            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            if (tracker != null)
            {
                if (grantItemDirectly || worldItemToEnable == null)
                {
                    tracker.NotifyCrateOpened(containedItem, interactor.Inventory);
                }

                string lootText = lootSummary.ToString().Trim();
                if (!string.IsNullOrEmpty(lootText))
                {
                    tracker.ShowTransientMessage($"Crate Loot: {lootText}", 3.0f);
                }
                else if (worldItemToEnable != null)
                {
                    tracker.ShowTransientMessage($"Crate smashed! Pick up {CollectibleItem.FormatItemName(containedItem)} [E].", 2.8f);
                }
            }

            if (disableAfterOpen)
            {
                Collider col = GetComponent<Collider>();
                if (col != null) col.enabled = false;
            }
        }

        private Color GetCategoryAccentColor() => category switch
        {
            CrateCategory.MilitarySupply => new Color(0.32f, 0.72f, 0.28f, 1f),
            CrateCategory.ElectricalComponent => new Color(0.28f, 0.85f, 1f, 1f),
            CrateCategory.Medical => new Color(1f, 0.28f, 0.28f, 1f),
            CrateCategory.RareLoot => new Color(1f, 0.82f, 0.22f, 1f),
            _ => new Color(0.75f, 0.54f, 0.30f, 1f)
        };

        private void ApplyCategoryTint()
        {
            if (intactVisual == null) return;
            Renderer[] rs = intactVisual.GetComponentsInChildren<Renderer>(true);
            Color tint = GetCategoryAccentColor();
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null) continue;
                rs[i].GetPropertyBlock(mpb);
                if (category != CrateCategory.OrdinaryWooden)
                {
                    mpb.SetColor("_EmissionColor", tint * 0.22f);
                    rs[i].SetPropertyBlock(mpb);
                }
            }
        }

        private void SpawnSplinterBurst()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material plankMat = new Material(shader);
            bool metallic = category == CrateCategory.MilitarySupply || category == CrateCategory.RareLoot || category == CrateCategory.ElectricalComponent;
            Color debColor = metallic ? Color.Lerp(new Color(0.32f, 0.36f, 0.40f), GetCategoryAccentColor(), 0.35f) : new Color(0.46f, 0.30f, 0.16f);
            if (plankMat.HasProperty("_BaseColor")) plankMat.SetColor("_BaseColor", debColor);
            if (plankMat.HasProperty("_Color")) plankMat.SetColor("_Color", debColor);
            if (metallic && plankMat.HasProperty("_Metallic")) plankMat.SetFloat("_Metallic", 0.75f);

            int pieces = category == CrateCategory.RareLoot ? 8 : 6;
            for (int i = 0; i < pieces; i++)
            {
                GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = "CrateFragment";
                Collider c = plank.GetComponent<Collider>();
                if (c != null) Destroy(c);

                float angle = i * (360f / pieces);
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                plank.transform.position = transform.position + Vector3.up * 0.28f + dir * 0.45f;
                plank.transform.rotation = Quaternion.Euler(18f * (i % 3), angle, 24f);
                plank.transform.localScale = metallic ? new Vector3(0.30f, 0.05f, 0.22f) : new Vector3(0.44f, 0.06f, 0.14f);

                Renderer r = plank.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = plankMat;

                Rigidbody rb = plank.AddComponent<Rigidbody>();
                rb.AddForce((dir + Vector3.up * 1.15f) * 2.9f, ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 4.5f, ForceMode.Impulse);
                Destroy(plank, 3.2f);
            }
        }

        private static float GetWorldMinY(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            float minY = go.transform.position.y;
            bool found = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || !renderers[i].enabled) continue;
                if (!found || renderers[i].bounds.min.y < minY)
                {
                    minY = renderers[i].bounds.min.y;
                    found = true;
                }
            }
            return minY;
        }
    }
}
