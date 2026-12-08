using System.Collections.Generic;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Interactive island campfire/brazier: light it with [E] (using 1 Wood or flint) to spawn roaring Fire VFX + warmth light.
    /// Also provides passive warmth healing to nearby players via PlayerHealth.
    /// </summary>
    public class CampfireInteractable : MonoBehaviour, IInteractable
    {
        private static readonly List<CampfireInteractable> ActiveFires = new List<CampfireInteractable>();

        [SerializeField] private bool requiresWood = false;
        [SerializeField] private GameObject fireEffectsRoot;
        [SerializeField] private Light fireLight;

        [Header("Light Flicker")]
        [SerializeField] private float flickerSpeed = 7.5f;
        [SerializeField] private float flickerAmount = 0.24f;

        private bool lit;
        private float baseLightIntensity = 3.2f;
        private float flickerSeed;
        private Vector3 baseLightLocalPos;
        private bool lightCached;

        public bool IsLit => lit;

        public static bool IsPointNearLitFire(Vector3 worldPos, float maxRadius)
        {
            float rSq = maxRadius * maxRadius;
            for (int i = ActiveFires.Count - 1; i >= 0; i--)
            {
                CampfireInteractable fire = ActiveFires[i];
                if (fire == null)
                {
                    ActiveFires.RemoveAt(i);
                    continue;
                }

                if (fire.lit && (fire.transform.position - worldPos).sqrMagnitude <= rSq)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnEnable()
        {
            if (!ActiveFires.Contains(this))
            {
                ActiveFires.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveFires.Remove(this);
        }

        public string InteractionPrompt
        {
            get
            {
                if (!lit)
                {
                    return requiresWood ? "Light Campfire (Needs 1 Wood) [E]" : "Light Campfire [E]";
                }

                InventorySystem inv = FindAnyObjectByType<InventorySystem>();
                if (inv != null && (inv.HasItem(ItemId.RawFish) || inv.HasItem(ItemId.RawMeat)))
                {
                    return "Cook Raw Fish / Meat on Fire [E]";
                }

                return "Campfire Burning (Warmth +HP nearby)";
            }
        }

        private void Awake()
        {
            flickerSeed = Random.Range(0f, 100f);
            CacheLightAndUpgradeParticles();
        }

        private void Update()
        {
            if (!lit || fireLight == null || !fireLight.enabled)
            {
                return;
            }

            float t = Time.time * flickerSpeed + flickerSeed;
            float n1 = Mathf.PerlinNoise(t, 0.37f);
            float n2 = Mathf.PerlinNoise(0.81f, t * 1.9f);
            float factor = Mathf.Lerp(1f - flickerAmount, 1f + flickerAmount, n1 * 0.65f + n2 * 0.35f);
            fireLight.intensity = baseLightIntensity * factor;

            if (lightCached)
            {
                float jitterX = (Mathf.PerlinNoise(t * 0.9f, 1.2f) - 0.5f) * 0.08f;
                float jitterZ = (Mathf.PerlinNoise(2.3f, t * 0.9f) - 0.5f) * 0.08f;
                float jitterY = (n2 - 0.5f) * 0.06f;
                fireLight.transform.localPosition = baseLightLocalPos + new Vector3(jitterX, jitterY, jitterZ);
            }
        }

        private void CacheLightAndUpgradeParticles()
        {
            if (fireLight != null && !lightCached)
            {
                baseLightIntensity = Mathf.Max(1.6f, fireLight.intensity);
                baseLightLocalPos = fireLight.transform.localPosition;
                lightCached = true;
            }

            if (fireEffectsRoot != null)
            {
                ParticleSystemRenderer[] renderers = fireEffectsRoot.GetComponentsInChildren<ParticleSystemRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    ParticleSystemRenderer pr = renderers[i];
                    if (pr == null) continue;
                    string n = pr.gameObject.name;
                    if (n.Contains("Smoke"))
                    {
                        pr.sharedMaterial = ProceduralVfxFactory.GetSoftParticleMaterial();
                    }
                    else
                    {
                        pr.sharedMaterial = ProceduralVfxFactory.GetAdditiveGlowMaterial();
                    }
                }
            }
        }

        public void Configure(bool startLit, bool needsWood, GameObject vfxRoot, Light lightRef)
        {
            lit = startLit;
            requiresWood = needsWood;
            fireEffectsRoot = vfxRoot;
            fireLight = lightRef;
            CacheLightAndUpgradeParticles();
            ApplyState();
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (interactor == null) return false;
            if (!lit) return true;
            return interactor.Inventory != null &&
                   (interactor.Inventory.HasItem(ItemId.RawFish) || interactor.Inventory.HasItem(ItemId.RawMeat));
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (interactor == null) return;

            if (lit)
            {
                CookCarriedFood(interactor.Inventory);
                return;
            }

            if (requiresWood)
            {
                if (interactor.Inventory == null || !interactor.Inventory.HasItem(ItemId.Wood, 1))
                {
                    FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                        "Need 1 Wood to light this campfire. Chop a palm tree with your Sword [Click]!", 2.8f);
                    return;
                }

                interactor.Inventory.RemoveItemAmount(ItemId.Wood, 1);
            }

            lit = true;
            ProceduralSfx.PlayAtPoint("build", transform.position, 0.7f);
            ProceduralVfxFactory.SpawnFireIgnitionFlash(transform.position, 1.15f);
            FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-0.45f, 0f, 0.25f);
            ApplyState();
            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            tracker?.NotifyCampfireLit();
            tracker?.ShowTransientMessage("Campfire lit! Warm beacon burning (+6 HP/s nearby).", 2.8f);
        }

        private void CookCarriedFood(InventorySystem inv)
        {
            if (inv == null) return;
            int fish = inv.GetCount(ItemId.RawFish);
            int meat = inv.GetCount(ItemId.RawMeat);
            if (fish <= 0 && meat <= 0) return;

            if (fish > 0)
            {
                inv.RemoveItemAmount(ItemId.RawFish, fish);
                inv.AddItemAmount(ItemId.CookedFish, fish);
            }

            if (meat > 0)
            {
                inv.RemoveItemAmount(ItemId.RawMeat, meat);
                inv.AddItemAmount(ItemId.CookedMeat, meat);
            }

            ProceduralSfx.PlayAtPoint("heal", transform.position, 0.65f);
            ProceduralVfxFactory.SpawnFireIgnitionFlash(transform.position + Vector3.up * 0.2f, 0.9f);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                $"Cooked {(fish > 0 ? $"+{fish} Fish " : "")}{(meat > 0 ? $"+{meat} Meat" : "")}! Press [K] to eat or sell to Merchant.", 3.0f);
        }

        private void ApplyState()
        {
            if (fireEffectsRoot != null) fireEffectsRoot.SetActive(lit);
            if (fireLight != null) fireLight.enabled = lit;
        }
    }
}
