using System.Collections;
using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Interactive island tree that can be chopped down with the Survival Sword (Left-Click or [E])
    /// to harvest Wood for building structures and signal bonfires.
    /// </summary>
    public class ChoppableTree : MonoBehaviour, IInteractable
    {
        [Header("Harvest")]
        [SerializeField] private int maxHits = 3;
        [SerializeField] private int woodReward = 2;
        [SerializeField] private float fallDegrees = 82f;

        private int remainingHits;
        private bool chopped;
        private Vector3 basePosition;
        private Quaternion baseRotation;
        private static Material cachedChipMat;

        public bool IsChopped => chopped;

        public string InteractionPrompt
        {
            get
            {
                if (chopped)
                {
                    return "Tree Harvested";
                }

                return $"Chop Tree for Wood [Click / E] ({remainingHits}/{maxHits})";
            }
        }

        private void Awake()
        {
            remainingHits = Mathf.Max(1, maxHits);
            basePosition = transform.position;
            baseRotation = transform.rotation;
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            return !chopped && interactor != null;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (chopped || interactor == null)
            {
                return;
            }

            SurvivalSwordController sword = interactor.GetComponentInChildren<SurvivalSwordController>();
            if (sword != null && !sword.HasSword)
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                    "No Sword equipped! Find and pick up your Survival Sword [E] first.", 2.6f);
                return;
            }

            if (sword != null && !sword.IsSwinging)
            {
                sword.TriggerSwing();
            }

            remainingHits--;
            ProceduralSfx.PlayAtPoint("wood_chop", transform.position + Vector3.up * 1.2f, 0.8f);
            ProceduralVfxFactory.SpawnWoodDustBurst(transform.position + Vector3.up * 1.15f);
            SpawnWoodChips();
            FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: remainingHits <= 0);
            FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-1.2f, Random.Range(-0.8f, 0.8f), 1.0f);
            GameStateManager.Instance?.TriggerHitstop(remainingHits <= 0 ? 0.036f : 0.024f);

            if (remainingHits > 0)
            {
                StopAllCoroutines();
                StartCoroutine(ShakeRoutine());
                return;
            }

            chopped = true;
            if (interactor.Inventory != null)
            {
                interactor.Inventory.AddItemAmount(ItemId.Wood, woodReward);
            }

            ProceduralSfx.PlayAtPoint("pickup", transform.position + Vector3.up * 1.2f, 0.7f);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                $"Chopped tree! Collected +{woodReward} Wood for building.", 2.8f);

            Collider[] cols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) cols[i].enabled = false;
            }

            StopAllCoroutines();
            StartCoroutine(FallAndFadeRoutine());
        }

        private IEnumerator ShakeRoutine()
        {
            float elapsed = 0f;
            while (elapsed < 0.22f)
            {
                elapsed += Time.deltaTime;
                float tilt = Mathf.Sin(elapsed * 45f) * 3.5f * (1f - elapsed / 0.22f);
                transform.rotation = baseRotation * Quaternion.Euler(tilt, 0f, tilt * 0.6f);
                yield return null;
            }

            transform.rotation = baseRotation;
        }

        private IEnumerator FallAndFadeRoutine()
        {
            float duration = 0.85f;
            float elapsed = 0f;
            Quaternion startRot = baseRotation;
            Quaternion endRot = baseRotation * Quaternion.Euler(fallDegrees, 0f, 12f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t;
                transform.rotation = Quaternion.Slerp(startRot, endRot, eased);
                yield return null;
            }

            yield return new WaitForSeconds(2.0f);
            gameObject.SetActive(false);
        }

        private void SpawnWoodChips()
        {
            if (cachedChipMat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                cachedChipMat = new Material(shader);
                Color c = new Color(0.55f, 0.36f, 0.18f);
                if (cachedChipMat.HasProperty("_BaseColor")) cachedChipMat.SetColor("_BaseColor", c);
                if (cachedChipMat.HasProperty("_Color")) cachedChipMat.SetColor("_Color", c);
            }

            for (int i = 0; i < 5; i++)
            {
                GameObject chip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chip.name = "WoodChip";
                Collider c = chip.GetComponent<Collider>();
                if (c != null) Destroy(c);

                Vector3 dir = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward;
                chip.transform.position = basePosition + Vector3.up * 1.15f + dir * 0.45f;
                chip.transform.localScale = new Vector3(0.24f, 0.08f, 0.14f);
                Renderer r = chip.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = cachedChipMat;

                Rigidbody rb = chip.AddComponent<Rigidbody>();
                rb.AddForce((dir + Vector3.up * 1.2f) * 2.5f, ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 5f, ForceMode.Impulse);
                Destroy(chip, 2.5f);
            }
        }
    }
}
