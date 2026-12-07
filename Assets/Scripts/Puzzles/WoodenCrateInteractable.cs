using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Official Wooden Crate wrapper: break or open once to reveal / grant a hidden collectible.
    /// Supports both [E] interaction and Left-Click strike.
    /// </summary>
    public class WoodenCrateInteractable : MonoBehaviour, IInteractable
    {
        [Header("Prompt")]
        [SerializeField] private string closedPrompt = "Break / Open Crate [E] or [Click]";
        [SerializeField] private string lockedPrompt = "Unlock Supply Cache Relay [E]";
        [SerializeField] private string openedPrompt = "Empty Crate";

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

        public bool IsOpened => opened;
        public ItemId ContainedItem => containedItem;
        public string InteractionPrompt => opened ? openedPrompt : (requireLockMiniGame ? lockedPrompt : closedPrompt);

        public void Configure(ItemId item, CollectibleItem revealItem, GameObject visualRoot, bool directGrant = false, int woodBonus = 0, int medkitBonus = 0, bool lockedMiniGame = false)
        {
            containedItem = item;
            worldItemToEnable = revealItem;
            intactVisual = visualRoot;
            grantItemDirectly = directGrant;
            bonusWood = Mathf.Max(0, woodBonus);
            bonusMedkits = Mathf.Max(0, medkitBonus);
            requireLockMiniGame = lockedMiniGame;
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

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor))
            {
                return;
            }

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

            OpenCrateNow(interactor);
        }

        private void OpenCrateNow(PlayerInteractor interactor)
        {
            if (opened || interactor == null)
            {
                return;
            }

            opened = true;
            ProceduralSfx.PlayAtPoint("crate_break", transform.position, 0.8f);
            ProceduralVfxFactory.SpawnWoodDustBurst(transform.position + Vector3.up * 0.45f);
            FindAnyObjectByType<GameHUD>()?.TriggerHitmarker(isKill: false);
            FindAnyObjectByType<FirstPersonPlayerController>()?.AddCameraImpulse(-1.1f, Random.Range(-0.7f, 0.7f), 0.9f);
            GameStateManager.Instance?.TriggerHitstop(0.025f);

            if (lidObject != null)
            {
                lidObject.transform.localRotation = Quaternion.Euler(openedLidLocalEuler);
            }

            if (breakOpenVisually)
            {
                if (intactVisual != null)
                {
                    float oldMinY = GetWorldMinY(intactVisual);
                    // Flatten slightly like a smashed crate base so OfficialVisual remains recognizable yet broken.
                    intactVisual.transform.localScale = new Vector3(
                        intactVisual.transform.localScale.x * 1.06f,
                        intactVisual.transform.localScale.y * 0.36f,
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

            if (interactor.Inventory != null)
            {
                if (bonusWood > 0) interactor.Inventory.AddItemAmount(ItemId.Wood, bonusWood);
                if (bonusMedkits > 0) interactor.Inventory.AddItemAmount(ItemId.Medkit, bonusMedkits);
            }

            ObjectiveTracker tracker = FindAnyObjectByType<ObjectiveTracker>();
            if (tracker != null)
            {
                if (grantItemDirectly || worldItemToEnable == null)
                {
                    tracker.NotifyCrateOpened(containedItem, interactor.Inventory);
                    if (bonusMedkits > 0 || bonusWood > 0)
                    {
                        string extra = bonusMedkits > 0 && bonusWood > 0
                            ? $"+{bonusWood} Wood & +{bonusMedkits} Medkit"
                            : (bonusMedkits > 0 ? $"+{bonusMedkits} Medkit ([H] to heal)" : $"+{bonusWood} Wood");
                        tracker.ShowTransientMessage($"Crate opened! Found {extra}!", 2.8f);
                    }
                }
                else
                {
                    tracker.ShowTransientMessage($"Crate broken open! Pick up the {CollectibleItem.FormatItemName(containedItem)}.", 3f);
                }
            }

            if (disableAfterOpen)
            {
                Collider col = GetComponent<Collider>();
                if (col != null)
                {
                    col.enabled = false;
                }
            }
        }

        private void SpawnSplinterBurst()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material plankMat = new Material(shader);
            Color woodColor = new Color(0.46f, 0.30f, 0.16f);
            if (plankMat.HasProperty("_BaseColor")) plankMat.SetColor("_BaseColor", woodColor);
            if (plankMat.HasProperty("_Color")) plankMat.SetColor("_Color", woodColor);

            for (int i = 0; i < 6; i++)
            {
                GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = "CrateSplinter";
                Collider c = plank.GetComponent<Collider>();
                if (c != null) Destroy(c);

                float angle = i * (360f / 6f);
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                plank.transform.position = transform.position + Vector3.up * 0.25f + dir * 0.45f;
                plank.transform.rotation = Quaternion.Euler(15f * (i % 3), angle, 20f);
                plank.transform.localScale = new Vector3(0.42f, 0.06f, 0.14f);

                Renderer r = plank.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = plankMat;

                Rigidbody rb = plank.AddComponent<Rigidbody>();
                rb.AddForce((dir + Vector3.up * 1.1f) * 2.6f, ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 4f, ForceMode.Impulse);
                Destroy(plank, 3.5f);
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
