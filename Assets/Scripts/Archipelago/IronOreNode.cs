using System.Collections;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Mineable metallic Iron Ore / Crystal vein on Iron Ridge Island & inside the Mine.
    /// Strike with [Click] or [E] to harvest Iron Ore (and bonus Gold Coins on Crystal veins).
    /// Picking up the Miner's Pickaxe doubles mining speed and adds +1 bonus Ore per vein!
    /// </summary>
    public class IronOreNode : MonoBehaviour, IInteractable
    {
        [SerializeField] private string veinDisplayName = "Iron Ore";
        [SerializeField] private int maxHits = 3;
        [SerializeField] private int oreYield = 2;
        [SerializeField] private int bonusCoins = 0;
        [SerializeField] private float respawnSeconds = 24f;
        [SerializeField] private Color sparkleColor = new Color(0.95f, 0.62f, 0.25f, 0.95f);

        private int remainingHits;
        private bool depleted;
        private int lastHitFrame = -1;
        private Transform visualRoot;
        private Vector3 baseScale = Vector3.one;
        private Quaternion baseRotation = Quaternion.identity;

        public bool IsDepleted => depleted;

        public string InteractionPrompt => depleted
            ? $"{veinDisplayName} Vein Depleted (Regenerating)"
            : $"Mine {veinDisplayName} [Click / E] ({remainingHits}/{maxHits})";

        public void Configure(string displayName, int hits = 3, int yieldOre = 2, int coins = 0, Color? glowColor = null)
        {
            if (!string.IsNullOrEmpty(displayName)) veinDisplayName = displayName;
            maxHits = Mathf.Max(1, hits);
            remainingHits = maxHits;
            oreYield = Mathf.Max(1, yieldOre);
            bonusCoins = Mathf.Max(0, coins);
            if (glowColor.HasValue) sparkleColor = glowColor.Value;
        }

        private void Awake()
        {
            remainingHits = Mathf.Max(1, maxHits);
            visualRoot = transform.Find("OreVisual") ?? transform;
            baseScale = visualRoot.localScale;
            baseRotation = visualRoot.localRotation;
        }

        public bool CanInteract(PlayerInteractor interactor) => !depleted && interactor != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (depleted || interactor == null) return;
            if (lastHitFrame == Time.frameCount) return;
            lastHitFrame = Time.frameCount;

            SurvivalSwordController sword = interactor.GetComponentInChildren<SurvivalSwordController>();
            if (sword != null && !sword.IsSwinging && sword.HasSword)
            {
                sword.TriggerSwing();
            }

            bool hasPickaxeEquipped = sword != null && sword.IsPickaxeEquipped;
            bool ownsPickaxe = sword != null && sword.HasPickaxe;
            int hitPower = hasPickaxeEquipped ? 2 : 1;
            remainingHits = Mathf.Max(0, remainingHits - hitPower);

            Vector3 vfxPos = transform.position + Vector3.up * 0.65f;
            ProceduralSfx.PlayAtPoint("anvil", vfxPos, hasPickaxeEquipped ? 0.88f : 0.72f);
            ProceduralVfxFactory.SpawnMiningSparks(vfxPos, sparkleColor);
            FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: remainingHits <= 0);
            FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-1.15f, Random.Range(-0.7f, 0.7f), 0.7f);
            GameStateManager.Instance?.TriggerHitstop(remainingHits <= 0 ? 0.036f : 0.022f);

            if (remainingHits > 0)
            {
                StopAllCoroutines();
                StartCoroutine(ShakeRoutine());
                return;
            }

            depleted = true;
            int totalOre = oreYield + ((hasPickaxeEquipped || ownsPickaxe) ? 1 : 0);
            bool isCoreDeposit = veinDisplayName.IndexOf("Core", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 veinDisplayName.IndexOf("Motherlode", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 veinDisplayName.IndexOf("Rich", System.StringComparison.OrdinalIgnoreCase) >= 0;
            int coreCount = isCoreDeposit ? ((hasPickaxeEquipped || ownsPickaxe) ? 2 : 1) : 1;
            int totalCoins = bonusCoins > 0 ? bonusCoins + ((hasPickaxeEquipped || ownsPickaxe) ? Mathf.Max(5, bonusCoins / 2) : 0) : 0;

            if (interactor.Inventory != null)
            {
                interactor.Inventory.AddItemAmount(ItemId.IronOre, totalOre);
                interactor.Inventory.AddItemAmount(ItemId.IronCoreOre, coreCount);
                bool isCobalt = veinDisplayName.IndexOf("Cobalt", System.StringComparison.OrdinalIgnoreCase) >= 0;
                bool isEmerald = veinDisplayName.IndexOf("Emerald", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 veinDisplayName.IndexOf("Motherlode", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (isCobalt)
                {
                    interactor.Inventory.AddItemAmount(ItemId.CobaltOre, hasPickaxeEquipped ? 2 : 1);
                }
                if (isEmerald)
                {
                    interactor.Inventory.AddItemAmount(ItemId.Emerald, 1);
                }
                if (totalCoins > 0)
                {
                    interactor.Inventory.AddItemAmount(ItemId.Coin, totalCoins);
                }
            }

            ProceduralSfx.PlayAtPoint("pickup", vfxPos, 0.78f);
            ProceduralVfxFactory.SpawnWoodDustBurst(vfxPos);
            ProceduralVfxFactory.SpawnPickupSparkle(vfxPos, sparkleColor);
            ProceduralVfxFactory.SpawnMiningSparks(vfxPos, sparkleColor);
            string coinPart = totalCoins > 0 ? $" & +{totalCoins} Coins" : string.Empty;
            string extraGem = veinDisplayName.IndexOf("Cobalt", System.StringComparison.OrdinalIgnoreCase) >= 0
                ? " + Cobalt"
                : (veinDisplayName.IndexOf("Emerald", System.StringComparison.OrdinalIgnoreCase) >= 0 || veinDisplayName.IndexOf("Motherlode", System.StringComparison.OrdinalIgnoreCase) >= 0 ? " + Emerald" : string.Empty);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                $"Mined +{coreCount} Iron Ore Core & +{totalOre} Ore{extraGem}{coinPart} from {veinDisplayName}! Smelt with Wood at the Iron Furnace.", 3.2f);

            StopAllCoroutines();
            StartCoroutine(DepleteAndRegenerateRoutine());
        }

        private IEnumerator ShakeRoutine()
        {
            float elapsed = 0f;
            while (elapsed < 0.2f)
            {
                elapsed += Time.deltaTime;
                float s = Mathf.Sin(elapsed * 52f) * 4.5f * (1f - elapsed / 0.2f);
                visualRoot.localRotation = baseRotation * Quaternion.Euler(s, 0f, s);
                yield return null;
            }

            visualRoot.localRotation = baseRotation;
        }

        private IEnumerator DepleteAndRegenerateRoutine()
        {
            if (visualRoot != null)
            {
                visualRoot.localScale = baseScale * 0.35f;
            }

            yield return new WaitForSeconds(respawnSeconds);

            depleted = false;
            remainingHits = Mathf.Max(1, maxHits);
            if (visualRoot != null)
            {
                visualRoot.localScale = baseScale;
                visualRoot.localRotation = baseRotation;
            }
        }
    }
}
