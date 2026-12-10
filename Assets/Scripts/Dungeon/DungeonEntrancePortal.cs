using UnityEngine;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Walk-through & interactable Dungeon Portal linking Dragon's Rest Island gatehouse
    /// with the 5-floor subterranean Decrepit Dungeon (plus Floor 5 Secret Escape back to shore).
    /// Supports automatic walk-through (both PhysX OnTriggerEnter AND reliable proximity check in Update)
    /// as well as pressing [E].
    /// </summary>
    public class DungeonEntrancePortal : MonoBehaviour, IInteractable
    {
        private static float nextPortalCooldownTime;

        [SerializeField] private Transform destinationPoint;
        [SerializeField] private bool entersDungeon = true;
        [SerializeField] private string promptOverride = "";
        [SerializeField] private string fallbackDestinationName = "";
        [SerializeField] private float autoEnterRadius = 2.15f;

        private FirstPersonPlayerController cachedPlayer;
        private float nextPlayerFindTime;

        public void Configure(Transform dest, bool entering, string customPrompt = "", string fallbackDestObjName = "")
        {
            destinationPoint = dest;
            entersDungeon = entering;
            promptOverride = customPrompt;
            if (!string.IsNullOrEmpty(fallbackDestObjName))
            {
                fallbackDestinationName = fallbackDestObjName;
            }
        }

        private void Awake()
        {
            BoxCollider bc = GetComponent<BoxCollider>();
            if (bc != null)
            {
                bc.isTrigger = true;
            }
            if (GetComponent<Rigidbody>() == null)
            {
                Rigidbody rb = gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            ResolveDestinationIfNeeded();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextPortalCooldownTime) return;
            if (GameStateManager.Instance != null && !GameStateManager.Instance.IsGameplayInputAllowed) return;

            if (cachedPlayer == null && Time.unscaledTime >= nextPlayerFindTime)
            {
                nextPlayerFindTime = Time.unscaledTime + 0.75f;
                cachedPlayer = FindAnyObjectByType<FirstPersonPlayerController>();
            }

            if (cachedPlayer == null || cachedPlayer.IsDead || cachedPlayer.IsInBoat) return;

            Vector3 p = cachedPlayer.transform.position;
            Vector3 c = transform.position;
            float horizDist = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(c.x, c.z));
            float vertDist = Mathf.Abs((p.y + 0.9f) - c.y);

            if (horizDist <= autoEnterRadius && vertDist <= 2.35f)
            {
                TeleportPlayer(cachedPlayer);
            }
        }

        private void ResolveDestinationIfNeeded()
        {
            if (destinationPoint != null) return;
            string search = !string.IsNullOrEmpty(fallbackDestinationName)
                ? fallbackDestinationName
                : (entersDungeon ? "F1_EntrySpawnPoint" : "DragonsRest_SurfaceReturnPoint");
            GameObject found = GameObject.Find(search);
            if (found != null) destinationPoint = found.transform;
        }

        public string InteractionPrompt => !string.IsNullOrWhiteSpace(promptOverride)
            ? promptOverride
            : (entersDungeon ? "Walk Through or Press [E] — Enter Decrepit Dungeon (5 Floors)" : "Walk Through or Press [E] — Exit to Dragon's Rest Island");

        public bool CanInteract(PlayerInteractor interactor)
        {
            ResolveDestinationIfNeeded();
            return destinationPoint != null && interactor != null;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            FirstPersonPlayerController pc = interactor.GetComponentInParent<FirstPersonPlayerController>();
            TeleportPlayer(pc);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Time.unscaledTime < nextPortalCooldownTime) return;
            FirstPersonPlayerController pc = other.GetComponentInParent<FirstPersonPlayerController>();
            if (pc == null) return;
            TeleportPlayer(pc);
        }

        private void TeleportPlayer(FirstPersonPlayerController pc)
        {
            if (pc == null || Time.unscaledTime < nextPortalCooldownTime) return;
            ResolveDestinationIfNeeded();
            if (destinationPoint == null) return;

            nextPortalCooldownTime = Time.unscaledTime + 1.6f;

            if (pc.IsInHorse && pc.MountedHorse != null)
            {
                pc.MountedHorse.DismountRider();
            }

            CharacterController cc = pc.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            pc.transform.position = destinationPoint.position + Vector3.up * 0.25f;
            pc.transform.rotation = Quaternion.Euler(0f, destinationPoint.eulerAngles.y, 0f);
            if (cc != null) cc.enabled = true;

            DungeonLevelManager dlm = DungeonLevelManager.EnsureInScene();
            if (entersDungeon)
            {
                dlm.EnterDungeon();
            }
            else
            {
                dlm.ExitDungeon();
                FindAnyObjectByType<GameHUD>()?.UpdateDragonBossBar(false, string.Empty, 1f, string.Empty);
            }

            ProceduralSfx.PlayAtPoint("build", destinationPoint.position, 0.8f);
            ProceduralVfxFactory.SpawnPickupSparkle(destinationPoint.position + Vector3.up * 1.1f, new Color(0.45f, 0.92f, 1f, 0.95f));
        }
    }
}
