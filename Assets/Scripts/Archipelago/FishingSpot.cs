using System.Collections;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Interactive dock / coastal fishing zone. Press [E] to cast a line, wait for a bite ripple,
    /// and reel in Raw Fish (plus occasional sunken Gold Coins) for cooking or trading.
    /// </summary>
    public class FishingSpot : MonoBehaviour, IInteractable
    {
        [SerializeField] private float castDuration = 1.65f;
        [SerializeField] private float spotCooldown = 2.0f;
        [SerializeField] private Transform bobberTransform;

        private bool busy;
        private float cooldownTimer;
        private Vector3 bobberBaseLocal;
        private Light spotLight;

        public string InteractionPrompt
        {
            get
            {
                if (busy) return "Reeling in fish... Hold steady!";
                if (cooldownTimer > 0f) return $"Fish scattering... ({cooldownTimer:F1}s)";
                return "Cast Fishing Line (Catch Raw Fish) [E]";
            }
        }

        private void Awake()
        {
            if (bobberTransform == null)
            {
                bobberTransform = transform.Find("FishingBobber");
            }

            if (bobberTransform != null)
            {
                bobberBaseLocal = bobberTransform.localPosition;
            }

            spotLight = GetComponentInChildren<Light>();
        }

        private void Update()
        {
            if (cooldownTimer > 0f)
            {
                cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
            }

            if (bobberTransform != null && !busy)
            {
                float bob = Mathf.Sin(Time.time * 2.6f) * 0.05f;
                bobberTransform.localPosition = bobberBaseLocal + new Vector3(0f, bob, 0f);
                bobberTransform.Rotate(0f, 18f * Time.deltaTime, 0f, Space.World);
            }

            if (spotLight != null)
            {
                spotLight.intensity = cooldownTimer > 0f ? 0.35f : (0.95f + 0.35f * Mathf.Sin(Time.time * 3f));
            }
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return !busy && cooldownTimer <= 0f && interactor != null && interactor.Inventory != null;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            FishingRodController rod = interactor.GetComponentInParent<FishingRodController>() ?? FindAnyObjectByType<FishingRodController>();
            rod?.PlaySpotCastAnimation(transform.position, castDuration);
            StartCoroutine(FishRoutine(interactor.Inventory));
        }

        private IEnumerator FishRoutine(InventorySystem inv)
        {
            busy = true;
            ProceduralSfx.PlayAtPoint("splash", transform.position, 0.55f);
            ProceduralVfxFactory.SpawnWaterSplash(transform.position, 0.75f);

            float elapsed = 0f;
            while (elapsed < castDuration)
            {
                elapsed += Time.deltaTime;
                if (bobberTransform != null)
                {
                    float dip = Mathf.Sin(elapsed * 18f) * 0.09f - (elapsed > castDuration * 0.65f ? 0.14f : 0f);
                    bobberTransform.localPosition = bobberBaseLocal + new Vector3(0f, dip, 0f);
                }

                yield return null;
            }

            int caught = Random.value < 0.35f ? 2 : 1;
            inv.AddItemAmount(ItemId.RawFish, caught);

            int bonusCoins = 0;
            if (Random.value < 0.30f)
            {
                bonusCoins = Random.Range(6, 15);
                inv.AddItemAmount(ItemId.Coin, bonusCoins);
            }

            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.75f);
            ProceduralVfxFactory.SpawnWaterSplash(transform.position, 1.35f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 0.45f, new Color(0.28f, 0.92f, 1f, 0.95f));

            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            tracker?.NotifyFishCaught(caught);
            string coinMsg = bonusCoins > 0 ? $" + {bonusCoins} sunken Coins!" : "!";
            tracker?.ShowTransientMessage($"Caught +{caught} Raw Fish{coinMsg} Cook on Fire or Sell to Merchant.", 3.0f);

            cooldownTimer = spotCooldown;
            busy = false;
        }
    }
}
