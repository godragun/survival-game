using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Fully rideable lagoon skiff. Walk near the boat and press [E] to board (proximity + raycast).
    /// Aboard: WASD drive, Space boost, mouse look, [E] disembark onto dock/shore.
    /// </summary>
    public class IslandBoatController : MonoBehaviour, IInteractable
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 8.5f;
        [SerializeField] private float turnSpeed = 78f;
        [SerializeField] private float boostMultiplier = 1.55f;
        [SerializeField] private float waterSurfaceY = -0.04f;
        [SerializeField] private float bobAmp = 0.05f;
        [SerializeField] private float bobSpeed = 1.6f;

        [Header("Board / Exit")]
        [SerializeField] private Transform seatPoint;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private float boardRadius = 5.5f;
        [SerializeField] private float maxGroundDriveHeight = 0.45f;

        private FirstPersonPlayerController boardedPlayer;
        private CharacterController boardedCc;
        private PlayerInteractor boardedInteractor;
        private bool occupied;
        private float bobPhase;
        private Vector3 visualBaseLocalPos;
        private Transform visualRoot;
        private Collider hullCollider;
        private bool promptNear;
        private float boardCooldown;

        public bool IsOccupied => occupied;
        public string InteractionPrompt => occupied
            ? "Disembark Boat [E]"
            : "Board Boat [E]  —  WASD drive / Space boost";

        public void Configure(Transform seat, Transform exit, float waterY)
        {
            seatPoint = seat;
            exitPoint = exit;
            waterSurfaceY = waterY;
            EnsureColliders();
        }

        private void Awake()
        {
            visualRoot = transform.Find("BoatVisual");
            if (visualRoot != null)
            {
                visualBaseLocalPos = visualRoot.localPosition;
            }

            if (seatPoint == null)
            {
                Transform found = transform.Find("SeatPoint");
                if (found != null) seatPoint = found;
            }

            if (exitPoint == null)
            {
                Transform found = transform.Find("ExitPoint");
                if (found != null) exitPoint = found;
            }

            EnsureColliders();
        }

        private void EnsureColliders()
        {
            hullCollider = GetComponent<BoxCollider>();
            if (hullCollider == null)
            {
                BoxCollider box = gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.45f, 0f);
                box.size = new Vector3(1.9f, 1.1f, 3.8f);
                hullCollider = box;
            }

            // Wide trigger so PlayerInteractor ray / proximity can always find the boat
            Transform zone = transform.Find("BoardTrigger");
            if (zone == null)
            {
                GameObject go = new GameObject("BoardTrigger");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                SphereCollider trigger = go.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = boardRadius * 0.55f;
                // Forward hits to this controller
                var bridge = go.AddComponent<BoatBoardTrigger>();
                bridge.Bind(this);
            }
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (interactor == null || boardCooldown > 0f) return false;

            if (occupied)
            {
                return boardedPlayer != null &&
                       interactor.GetComponentInParent<FirstPersonPlayerController>() == boardedPlayer;
            }

            FirstPersonPlayerController pc = interactor.GetComponentInParent<FirstPersonPlayerController>();
            if (pc == null || pc.IsInBoat) return false;
            return HorizontalDistance(pc.transform.position, transform.position) <= boardRadius;
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (interactor == null || boardCooldown > 0f) return;
            FirstPersonPlayerController pc = interactor.GetComponentInParent<FirstPersonPlayerController>();
            if (pc == null) return;

            if (occupied)
            {
                if (pc == boardedPlayer) Disembark();
                return;
            }

            Board(pc);
        }

        private void Board(FirstPersonPlayerController player)
        {
            if (player == null || occupied) return;

            boardedPlayer = player;
            boardedCc = player.GetComponent<CharacterController>();
            boardedInteractor = player.GetComponentInChildren<PlayerInteractor>(true);
            occupied = true;
            boardCooldown = 0.35f;

            player.SetBoatRiding(true);
            if (boardedCc != null) boardedCc.enabled = false;

            Transform seat = seatPoint != null ? seatPoint : transform;
            player.transform.SetParent(seat, false);
            player.transform.localPosition = Vector3.zero;
            player.transform.localRotation = Quaternion.identity;

            // Avoid solid hull pushing the seated player
            if (hullCollider != null) hullCollider.enabled = false;

            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.55f);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                "Boat boarded! WASD drive  |  Space boost  |  [E] get off", 3.0f);
        }

        private void Disembark()
        {
            if (!occupied || boardedPlayer == null) return;

            Vector3 exitPos = ResolveExitPosition();

            boardedPlayer.transform.SetParent(null, true);
            boardedPlayer.transform.position = exitPos;
            boardedPlayer.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            boardedPlayer.SetBoatRiding(false);

            if (boardedCc != null)
            {
                boardedCc.enabled = true;
            }

            if (hullCollider != null) hullCollider.enabled = true;

            ProceduralSfx.PlayAtPoint("build", transform.position, 0.4f);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Left the boat.", 1.8f);

            boardedPlayer = null;
            boardedCc = null;
            boardedInteractor = null;
            occupied = false;
            boardCooldown = 0.35f;
        }

        private Vector3 ResolveExitPosition()
        {
            Transform exit = exitPoint != null ? exitPoint : transform;
            Vector3 exitPos = exit.position;

            // Prefer nearby dock plank / shore above water
            Collider[] hits = Physics.OverlapSphere(transform.position, 6.5f, ~0, QueryTriggerInteraction.Ignore);
            float bestScore = float.MinValue;
            Vector3 best = exitPos;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i];
                if (c == null || c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<FirstPersonPlayerController>() != null) continue;
                if (c.GetComponentInParent<IslandBoatController>() != null) continue;

                Vector3 p = c.ClosestPoint(transform.position + Vector3.up * 0.5f);
                if (p.y < 0.2f) continue;
                float dist = HorizontalDistance(p, transform.position);
                float score = p.y * 2f - dist;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = p + Vector3.up * 0.2f;
                }
            }

            if (bestScore > float.MinValue)
            {
                exitPos = best;
            }
            else
            {
                Terrain t = Terrain.activeTerrain;
                if (t != null)
                {
                    float ground = t.SampleHeight(exitPos) + t.transform.position.y;
                    exitPos.y = Mathf.Max(ground + 0.2f, 0.55f);
                }
                else if (exitPos.y < 0.4f)
                {
                    exitPos.y = 0.7f;
                }
            }

            return exitPos;
        }

        private void Update()
        {
            if (boardCooldown > 0f) boardCooldown -= Time.deltaTime;

            BobVisual();
            HandleProximityBoardPrompt();

            if (!occupied || boardedPlayer == null) return;

            bool allow = GameStateManager.Instance == null || GameStateManager.Instance.IsGameplayInputAllowed;
            if (!allow) return;

            // Disembark while seated (dedicated path — avoids raycast miss inside hull)
            if (boardCooldown <= 0f && ReadInteractPressed())
            {
                Disembark();
                return;
            }

            Vector2 move = ReadMove();
            bool boost = ReadBoost();

            float yaw = move.x * turnSpeed * Time.deltaTime;
            transform.Rotate(0f, yaw, 0f, Space.World);

            float throttle = move.y * moveSpeed * (boost ? boostMultiplier : 1f);
            Vector3 delta = transform.forward * throttle * Time.deltaTime;
            Vector3 next = transform.position + delta;
            next.y = waterSurfaceY;

            // Soft shore clamp — stay in water / shallow edge only
            Terrain t = Terrain.activeTerrain;
            if (t != null)
            {
                float ground = t.SampleHeight(next) + t.transform.position.y;
                if (ground > maxGroundDriveHeight)
                {
                    // Try sliding sideways along shore instead of stopping dead
                    Vector3 right = transform.right;
                    Vector3 a = transform.position + right * (throttle * Time.deltaTime);
                    Vector3 b = transform.position - right * (throttle * Time.deltaTime);
                    a.y = waterSurfaceY;
                    b.y = waterSurfaceY;
                    float ga = t.SampleHeight(a) + t.transform.position.y;
                    float gb = t.SampleHeight(b) + t.transform.position.y;
                    if (ga <= maxGroundDriveHeight) next = a;
                    else if (gb <= maxGroundDriveHeight) next = b;
                    else next = transform.position;
                    next.y = waterSurfaceY;
                }
            }

            transform.position = next;

            // Keep rider locked to seat; mouse look still rotates player / CameraPivot
            if (seatPoint != null && boardedPlayer.transform.parent == seatPoint)
            {
                boardedPlayer.transform.localPosition = Vector3.zero;
            }
            else if (seatPoint != null)
            {
                boardedPlayer.transform.position = seatPoint.position;
            }
        }

        private void HandleProximityBoardPrompt()
        {
            if (occupied) return;

            FirstPersonPlayerController pc = FindAnyObjectByType<FirstPersonPlayerController>();
            if (pc == null || pc.IsInBoat) return;

            float dist = HorizontalDistance(pc.transform.position, transform.position);
            bool near = dist <= boardRadius;
            if (near && boardCooldown <= 0f && ReadInteractPressed())
            {
                Board(pc);
                return;
            }

            if (near != promptNear)
            {
                promptNear = near;
                if (near)
                {
                    PlayerInteractor interactor = pc.GetComponentInChildren<PlayerInteractor>(true);
                    // Soft HUD nudge when standing next to the boat without aiming perfectly
                    if (interactor != null && !interactor.HasTarget)
                    {
                        FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                            "Press [E] to board the boat", 1.4f);
                    }
                }
            }
        }

        private void BobVisual()
        {
            bobPhase += Time.deltaTime * bobSpeed;
            if (visualRoot == null) return;
            float bob = Mathf.Sin(bobPhase) * bobAmp;
            float roll = Mathf.Sin(bobPhase * 0.7f) * 1.8f;
            visualRoot.localPosition = visualBaseLocalPos + new Vector3(0f, bob, 0f);
            visualRoot.localRotation = Quaternion.Euler(bob * 10f, 0f, roll);
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static Vector2 ReadMove()
        {
            float x = 0f;
            float y = 0f;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) x -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) x += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) y -= 1f;
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) y += 1f;
            }
#endif
            if (Mathf.Approximately(x, 0f) && Mathf.Approximately(y, 0f))
            {
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
            }

            return new Vector2(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(y, -1f, 1f));
        }

        private static bool ReadBoost()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) return true;
#endif
            return Input.GetKey(KeyCode.Space);
        }

        private static bool ReadInteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null &&
                (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame))
            {
                return true;
            }
#endif
            return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F);
        }
    }

    /// <summary>
    /// Trigger child that routes collider hits to the parent IslandBoatController for raycast interact.
    /// </summary>
    public class BoatBoardTrigger : MonoBehaviour, IInteractable
    {
        private IslandBoatController boat;

        public void Bind(IslandBoatController owner)
        {
            boat = owner;
        }

        public string InteractionPrompt => boat != null ? boat.InteractionPrompt : "Board Boat [E]";

        public bool CanInteract(PlayerInteractor interactor)
        {
            return boat != null && boat.CanInteract(interactor);
        }

        public void Interact(PlayerInteractor interactor)
        {
            boat?.Interact(interactor);
        }
    }
}
