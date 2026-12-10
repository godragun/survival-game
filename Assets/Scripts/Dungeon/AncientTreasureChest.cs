using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Small destructible gilded Ancient Treasure Chest in Floor 5 (Golden Treasure Vault) right after the Last Dragon.
    /// Open with [E] or attack with Gun/Sword/Pickaxe to burst Gold Coins & reveal the Ancient Signal Rod (Last Signal Relic)!
    /// </summary>
    public class AncientTreasureChest : MonoBehaviour, IInteractable
    {
        [SerializeField] private int maxHits = 1;
        [SerializeField] private AncientSignalCorePickup coreRewardPrefab;

        private int remainingHits;
        private bool shattered;
        private int lastHitFrame = -1;

        public bool IsShattered => shattered;
        public string InteractionPrompt => shattered
            ? string.Empty
            : "Open Small Golden Treasure Chest [E / Attack] — Claim Ancient Signal Rod";

        public void BindCorePickup(AncientSignalCorePickup core) => coreRewardPrefab = core;

        private void Awake()
        {
            remainingHits = Mathf.Max(1, maxHits);
        }

        public bool CanInteract(PlayerInteractor interactor) => !shattered && interactor != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            ApplyChestDamage(1, interactor);
        }

        public void ApplyChestDamage(int power, PlayerInteractor interactor)
        {
            if (shattered || lastHitFrame == Time.frameCount) return;
            lastHitFrame = Time.frameCount;

            DragonController boss = DragonController.FindMainVaultBoss();
            if (boss != null && !boss.IsDefeated)
            {
                ProceduralSfx.PlayAtPoint("minigame_fail", transform.position, 0.7f);
                ProceduralVfxFactory.SpawnMiningSparks(transform.position + Vector3.up * 0.6f, new Color(1f, 0.32f, 0.18f, 1f));
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                    "Vault Seal Active! Slay THE ANCIENT DRAGON first to claim the Ancient Signal Rod!", 3.2f);
                return;
            }

            remainingHits = Mathf.Max(0, remainingHits - Mathf.Max(1, power));
            ProceduralSfx.PlayAtPoint("anvil", transform.position, 0.85f);
            ProceduralVfxFactory.SpawnMiningSparks(transform.position + Vector3.up * 0.6f, new Color(1f, 0.85f, 0.22f, 1f));
            FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: remainingHits <= 0);
            FindAnyObjectByType<DragonAwarenessSystem>()?.ReportNoise(transform.position, 0.25f);

            if (remainingHits > 0) return;

            shattered = true;
            ProceduralSfx.PlayAtPoint("victory", transform.position, 0.78f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 0.8f, new Color(1f, 0.88f, 0.25f, 1f));
            ProceduralVfxFactory.SpawnBurst("VFX_GoldenVaultBurst", transform.position + Vector3.up * 0.65f,
                new Color(1f, 0.88f, 0.24f, 1f), new Color(1f, 0.62f, 0.12f, 0.9f),
                count: 34, minSpeed: 2.5f, maxSpeed: 8.5f, minSize: 0.08f, maxSize: 0.22f, lifetime: 1.4f, gravity: 2.8f, radius: 0.4f, additive: true);

            if (interactor != null && interactor.Inventory != null)
            {
                interactor.Inventory.AddItemAmount(ItemId.Coin, 75);
            }

            if (coreRewardPrefab != null)
            {
                coreRewardPrefab.gameObject.SetActive(true);
            }
            else
            {
                AncientSignalCorePickup.SpawnAt(transform.position + Vector3.up * 0.95f);
            }

            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                "Golden Treasure Opened! +75 Gold Coins — Claim the ANCIENT SIGNAL ROD (Last Signal Relic) [E]!", 4.2f);

            Transform lid = transform.Find("ChestLid");
            if (lid != null)
            {
                lid.localRotation = Quaternion.Euler(-115f, 0f, 0f);
            }
            Collider c = GetComponent<Collider>();
            if (c != null) c.enabled = false;
        }
    }
}
