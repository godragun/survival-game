using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Player health, damage vignette feedback, Medkit quick-heal [H], and campfire warmth recovery.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth = 100f;
        [SerializeField] private float invulnerabilitySeconds = 0.5f;
        [SerializeField] private float medkitHealAmount = 45f;

        private float invulnTimer;
        private float damageFlashAlpha;
        private float warmthVfxTimer;
        private InventorySystem inventory;

        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public float Health01 => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
        public float DamageFlashAlpha => damageFlashAlpha;
        public bool IsDead => currentHealth <= 0f;

        public event Action<float, float> OnHealthChanged;

        private void Awake()
        {
            currentHealth = maxHealth;
            invulnTimer = 0f;
            damageFlashAlpha = 0f;
            inventory = GetComponent<InventorySystem>() ?? GetComponentInParent<InventorySystem>();
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        private void Update()
        {
            if (damageFlashAlpha > 0f)
            {
                damageFlashAlpha = Mathf.Max(0f, damageFlashAlpha - Time.deltaTime * 2.2f);
            }

            if (invulnTimer > 0f)
            {
                invulnTimer -= Time.deltaTime;
            }

            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsGameplayInputAllowed)
            {
                return;
            }

            if (IsDead)
            {
                return;
            }

            // Warmth heal near lit campfires / bonfires
            if (currentHealth < maxHealth && CampfireInteractable.IsPointNearLitFire(transform.position, 4.6f))
            {
                Heal(6f * Time.deltaTime, silent: true);
                warmthVfxTimer -= Time.deltaTime;
                if (warmthVfxTimer <= 0f)
                {
                    warmthVfxTimer = 0.85f;
                    ProceduralVfxFactory.SpawnHealingPulse(transform.position);
                }
            }

            // [H] Quick-use Medkit, [K] Quick-eat Cooked Fish or Cooked Meat
            if (ReadHealPressed())
            {
                TryUseMedkit();
            }
            else if (ReadEatPressed())
            {
                TryEatCookedFood();
            }
        }

        public void SetMaxHealth(float newMax, bool healFull = true)
        {
            maxHealth = Mathf.Max(20f, newMax);
            if (healFull) currentHealth = maxHealth;
            else currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void SetHealth(float hp)
        {
            currentHealth = Mathf.Clamp(hp, 0f, maxHealth);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void UpgradeMaxHealth(float bonusHp)
        {
            maxHealth += Mathf.Max(0f, bonusHp);
            currentHealth = maxHealth;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            ProceduralSfx.PlayAtPoint("upgrade", transform.position, 0.75f);
            ProceduralVfxFactory.SpawnHealingPulse(transform.position);
        }

        public bool TryEatCookedFood()
        {
            if (inventory == null) inventory = GetComponent<InventorySystem>() ?? GetComponentInParent<InventorySystem>();
            if (inventory == null) return false;

            ItemId food = inventory.HasItem(ItemId.CookedMeat)
                ? ItemId.CookedMeat
                : (inventory.HasItem(ItemId.CookedFish)
                    ? ItemId.CookedFish
                    : (inventory.HasItem(ItemId.Mango)
                        ? ItemId.Mango
                        : (inventory.HasItem(ItemId.Egg) ? ItemId.Egg : ItemId.None)));
            if (food == ItemId.None)
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                    "No food! Gather Mangoes/Eggs or cook Raw Fish / Meat at a Campfire.", 2.5f);
                return false;
            }

            if (currentHealth >= maxHealth - 0.5f)
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Health is already full.", 1.8f);
                return false;
            }

            float restore = food == ItemId.CookedMeat ? 40f : (food == ItemId.CookedFish ? 32f : (food == ItemId.Mango ? 25f : 18f));
            inventory.RemoveItemAmount(food, 1);
            Heal(restore, silent: false);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                $"Ate {CollectibleItem.FormatItemName(food)} (+{Mathf.RoundToInt(restore)} HP)!", 2.2f);
            return true;
        }

        public bool TryUseMedkit()
        {
            if (inventory == null)
            {
                inventory = GetComponent<InventorySystem>() ?? GetComponentInParent<InventorySystem>();
            }

            if (inventory == null || !inventory.HasItem(ItemId.Medkit))
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                    "No Medkits! Break Wooden Crates or defeat Infected for Medkits.", 2.4f);
                return false;
            }

            if (currentHealth >= maxHealth - 0.5f)
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Health is already full.", 1.8f);
                return false;
            }

            inventory.RemoveItemAmount(ItemId.Medkit, 1);
            Heal(medkitHealAmount, silent: false);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                $"Used Medkit (+{Mathf.RoundToInt(medkitHealAmount)} HP)!", 2.2f);
            return true;
        }

        public void Heal(float amount, bool silent = false)
        {
            if (IsDead || amount <= 0f) return;

            float next = Mathf.Min(maxHealth, currentHealth + amount);
            if (Mathf.Approximately(next, currentHealth)) return;

            currentHealth = next;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (!silent)
            {
                ProceduralSfx.PlayAtPoint("heal", transform.position, 0.7f);
                ProceduralVfxFactory.SpawnHealingPulse(transform.position);
            }
        }

        public void TakeDamage(float amount, Vector3 sourceWorldPos, string deathBanner = null, bool bypassInvulnerability = false)
        {
            if (IsDead || amount <= 0f) return;

            if (!bypassInvulnerability && invulnTimer > 0f)
            {
                return;
            }

            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsGameplayInputAllowed)
            {
                return;
            }

            if (!bypassInvulnerability)
            {
                invulnTimer = invulnerabilitySeconds;
            }

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            damageFlashAlpha = Mathf.Clamp01(Mathf.Max(damageFlashAlpha, 0.58f));
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            ProceduralSfx.PlayAtPoint("player_hurt", transform.position, 0.75f);
            VoiceAndEffortAudio.PlayEffortGrunt(transform.position, 0.72f, 0.85f, 1.02f);
            GetComponent<FirstPersonPlayerController>()?.AddCameraImpulse(
                UnityEngine.Random.Range(-1.8f, 1.4f),
                UnityEngine.Random.Range(-1.5f, 1.5f),
                UnityEngine.Random.Range(-2.6f, 2.6f));

            // Light directional knockback away from threat
            CharacterController cc = GetComponent<CharacterController>();
            if (cc != null && cc.enabled && sourceWorldPos != Vector3.zero)
            {
                Vector3 push = transform.position - sourceWorldPos;
                push.y = 0f;
                if (push.sqrMagnitude > 0.001f)
                {
                    cc.Move(push.normalized * 0.45f);
                }
            }

            if (currentHealth <= 0f)
            {
                if (!string.IsNullOrWhiteSpace(deathBanner))
                {
                    FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(deathBanner, 3f);
                }

                GameStateManager.Instance?.TriggerGameOver();
            }
        }

        private static bool ReadHealPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame) return true;
#endif
            return Input.GetKeyDown(KeyCode.H);
        }

        private static bool ReadEatPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame) return true;
#endif
            return Input.GetKeyDown(KeyCode.K);
        }
    }
}
