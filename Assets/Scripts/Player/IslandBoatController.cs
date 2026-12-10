using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Rideable lagoon boat with realistic forward bow orientation (+Z), water acceleration/drag,
    /// rudder steering, turn roll/pitch response, bubbly wake trail, and smooth shoreline sliding.
    /// Walk near the boat and press [E] to board; aboard: W/S throttle, A/D steer, Space boost, [E] disembark.
    /// </summary>
    public class IslandBoatController : MonoBehaviour, IInteractable
    {
        [Header("Movement & Physics")]
        [SerializeField] private float moveSpeed = 9.2f;
        [SerializeField] private float reverseSpeed = 4.2f;
        [SerializeField] private float turnSpeed = 68f;
        [SerializeField] private float acceleration = 13.5f;
        [SerializeField] private float waterDrag = 4.4f;
        [SerializeField] private float boostMultiplier = 1.55f;
        [SerializeField] private float waterSurfaceY = -0.04f;
        [SerializeField] private float bobAmp = 0.055f;
        [SerializeField] private float bobSpeed = 1.65f;

        [Header("Board / Exit")]
        [SerializeField] private Transform seatPoint;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private float boardRadius = 5.5f;
        [SerializeField] private float maxGroundDriveHeight = -0.35f;
        [SerializeField] private float worldHalfLimit = 160f;

        private FirstPersonPlayerController boardedPlayer;
        private CharacterController boardedCc;
        private bool occupied;
        private float bobPhase;
        private Vector3 visualBaseLocalPos;
        private Quaternion visualBaseLocalRot = Quaternion.identity;
        private Transform visualRoot;
        private Collider hullCollider;
        private TrailRenderer wakeTrail;
        private bool promptNear;
        private float boardCooldown;
        private float currentSpeed;
        private float currentTurnRate;
        private float wakeSplashTimer;
        private Transform horseCargoPoint;
        private GameObject horseTransportBarge;
        private WildAnimalAI carriedHorse;
        private FirstPersonPlayerController cachedPlayerRef;
        private ObjectiveTracker cachedTrackerRef;
        private float nextRefLookupTime;

        public bool IsOccupied => occupied;
        public bool HasCarriedHorse => carriedHorse != null && !carriedHorse.IsDead;
        public Transform HorseCargoPoint => EnsureHorseCargoPoint();
        public float MotorSpeedMultiplier { get; private set; } = 1f;

        public void UpgradeMotor(float multiplier)
        {
            MotorSpeedMultiplier = Mathf.Max(MotorSpeedMultiplier, multiplier);
            ProceduralSfx.PlayAtPoint("upgrade", transform.position, 0.7f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 0.6f, new Color(0.25f, 0.92f, 1f, 0.95f));
        }
        public string InteractionPrompt => occupied
            ? "Disembark Boat [E]"
            : "Board Boat [E]  —  W/S Throttle • A/D Steer • Space Boost";

        public void Configure(Transform seat, Transform exit, float waterY)
        {
            seatPoint = seat;
            exitPoint = exit;
            waterSurfaceY = waterY;
            EnsureCollidersAndVisualAlignment();
        }

        private void Awake()
        {
            visualRoot = transform.Find("BoatVisual");
            if (visualRoot != null)
            {
                visualBaseLocalPos = visualRoot.localPosition;
                visualBaseLocalRot = visualRoot.localRotation;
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

            EnsureCollidersAndVisualAlignment();
            wakeTrail = ProceduralVfxFactory.AttachBoatWakeTrail(transform, new Vector3(0f, 0.08f, -1.65f));
        }

        private void EnsureCollidersAndVisualAlignment()
        {
            // Safety alignment: ensure BoatVisual hull length ALWAYS runs along Boat +Z (bow forward)
            if (visualRoot != null)
            {
                Quaternion savedWorld = transform.rotation;
                transform.rotation = Quaternion.identity;

                Renderer[] rs = visualRoot.GetComponentsInChildren<Renderer>(true);
                if (rs.Length > 0)
                {
                    Bounds b = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++)
                    {
                        if (rs[i] != null && rs[i].enabled) b.Encapsulate(rs[i].bounds);
                    }

                    // If boat mesh is still oriented sideways (width X > length Z), rotate +90 Y so bow faces +Z
                    if (b.size.x > b.size.z * 1.35f)
                    {
                        visualRoot.Rotate(0f, 90f, 0f, Space.World);
                        visualBaseLocalRot = visualRoot.localRotation;
                        b = rs[0].bounds;
                        for (int i = 1; i < rs.Length; i++)
                        {
                            if (rs[i] != null && rs[i].enabled) b.Encapsulate(rs[i].bounds);
                        }
                        visualRoot.position += new Vector3(transform.position.x - b.center.x, 0f, transform.position.z - b.center.z);
                        visualBaseLocalPos = visualRoot.localPosition;
                    }
                }

                transform.rotation = savedWorld;
            }

            hullCollider = GetComponent<BoxCollider>();
            if (hullCollider == null)
            {
                BoxCollider box = gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.45f, 0f);
                box.size = new Vector3(1.85f, 1.15f, 4.1f);
                hullCollider = box;
            }

            Transform zone = transform.Find("BoardTrigger");
            if (zone == null)
            {
                GameObject go = new GameObject("BoardTrigger");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                SphereCollider trigger = go.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = boardRadius * 0.55f;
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
            occupied = true;
            boardCooldown = 0.35f;

            player.SetBoatRiding(true);
            if (boardedCc != null) boardedCc.enabled = false;

            Transform seat = seatPoint != null ? seatPoint : transform;
            player.transform.SetParent(seat, false);
            player.transform.localPosition = Vector3.zero;
            player.transform.localRotation = Quaternion.identity;

            if (hullCollider != null) hullCollider.enabled = false;

            // Automatically load any nearby following Tamed Horse onto the boat!
            if (!HasCarriedHorse)
            {
                WildAnimalAI[] animals = FindObjectsByType<WildAnimalAI>();
                for (int i = 0; i < animals.Length; i++)
                {
                    WildAnimalAI a = animals[i];
                    if (a != null && !a.IsDead && a.Species == AnimalSpecies.Horse && a.IsTamed && a.IsFollowing && !a.IsOnBoat)
                    {
                        if (HorizontalDistance(a.transform.position, transform.position) <= 11f)
                        {
                            TryLoadHorse(a);
                            break;
                        }
                    }
                }
            }

            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.55f);
            ProceduralVfxFactory.SpawnWaterSplash(transform.position + transform.forward * 1.1f, 0.75f);
            string horseCue = HasCarriedHorse ? " (Tamed Horse aboard!)" : "";
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                $"Boat boarded{horseCue}! W/S Drive  |  A/D Steer  |  Space Boost  |  [E] Exit", 3.2f);
        }

        public bool TryLoadHorse(WildAnimalAI horse)
        {
            if (horse == null || horse.IsDead || horse.Species != AnimalSpecies.Horse || !horse.IsTamed || HasCarriedHorse)
            {
                return false;
            }

            EnsureHorseCargoPoint();
            carriedHorse = horse;
            if (horseTransportBarge != null) horseTransportBarge.SetActive(true);
            horse.BoardBoat(this);
            ProceduralSfx.PlayAtPoint("pickup", transform.position, 0.65f);
            ProceduralVfxFactory.SpawnPickupSparkle(HorseCargoPoint.position + Vector3.up * 0.6f, new Color(0.35f, 1f, 0.65f, 0.95f));
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                "Tamed Horse boarded on the Towed Raft! Full size preserved — Sail anywhere & press [E] to disembark.", 3.4f);
            return true;
        }

        private Transform EnsureHorseCargoPoint()
        {
            if (horseCargoPoint != null) return horseCargoPoint;
            Transform existingBarge = transform.Find("HorseTransportBarge");
            if (existingBarge != null)
            {
                horseTransportBarge = existingBarge.gameObject;
                Transform deckAnchor = existingBarge.Find("HorseCargoPoint");
                if (deckAnchor != null)
                {
                    horseCargoPoint = deckAnchor;
                    return horseCargoPoint;
                }
            }

            // Build a stable, level towed timber barge behind the skiff so the horse rides at 100% scale with zero boat hull clipping
            GameObject barge = new GameObject("HorseTransportBarge");
            barge.transform.SetParent(transform, false);
            barge.transform.localPosition = new Vector3(0f, 0.04f, -4.15f);
            barge.transform.localRotation = Quaternion.identity;
            barge.transform.localScale = Vector3.one;
            horseTransportBarge = barge;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material timberMat = new Material(lit);
            timberMat.color = new Color(0.45f, 0.29f, 0.15f, 1f);
            timberMat.SetFloat("_Smoothness", 0.22f);
            Material railMat = new Material(lit);
            railMat.color = new Color(0.34f, 0.22f, 0.12f, 1f);
            railMat.SetFloat("_Smoothness", 0.25f);
            Material ropeMat = new Material(lit);
            ropeMat.color = new Color(0.72f, 0.62f, 0.42f, 1f);
            ropeMat.SetFloat("_Smoothness", 0.12f);

            // Wide plank deck + float pontoons (3.2m long x 2.25m wide)
            CreateBargePart(barge.transform, "DeckPlatform", PrimitiveType.Cube, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(2.25f, 0.14f, 3.25f), timberMat, keepCollider: true);
            CreateBargePart(barge.transform, "PontoonL", PrimitiveType.Capsule, new Vector3(-0.98f, 0.02f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.34f, 1.75f, 0.34f), railMat, keepCollider: false);
            CreateBargePart(barge.transform, "PontoonR", PrimitiveType.Capsule, new Vector3(0.98f, 0.02f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.34f, 1.75f, 0.34f), railMat, keepCollider: false);

            // Corner hitch posts + side safety rails (open bow/stern edges so horse visual is clear)
            float[] px = { -1.02f, 1.02f, -1.02f, 1.02f };
            float[] pz = { -1.42f, -1.42f, 1.42f, 1.42f };
            for (int i = 0; i < 4; i++)
            {
                CreateBargePart(barge.transform, $"BargePost_{i}", PrimitiveType.Cylinder, new Vector3(px[i], 0.48f, pz[i]), Vector3.zero, new Vector3(0.11f, 0.34f, 0.11f), railMat, keepCollider: false);
            }
            CreateBargePart(barge.transform, "RailL", PrimitiveType.Cube, new Vector3(-1.02f, 0.68f, 0f), Vector3.zero, new Vector3(0.08f, 0.08f, 2.90f), railMat, keepCollider: false);
            CreateBargePart(barge.transform, "RailR", PrimitiveType.Cube, new Vector3(1.02f, 0.68f, 0f), Vector3.zero, new Vector3(0.08f, 0.08f, 2.90f), railMat, keepCollider: false);

            // Twin tow ropes connecting barge front posts to skiff stern
            CreateBargePart(barge.transform, "TowRopeL", PrimitiveType.Cylinder, new Vector3(-0.74f, 0.34f, 1.85f), new Vector3(88f, -14f, 0f), new Vector3(0.045f, 0.72f, 0.045f), ropeMat, keepCollider: false);
            CreateBargePart(barge.transform, "TowRopeR", PrimitiveType.Cylinder, new Vector3(0.74f, 0.34f, 1.85f), new Vector3(88f, 14f, 0f), new Vector3(0.045f, 0.72f, 0.045f), ropeMat, keepCollider: false);

            GameObject go = new GameObject("HorseCargoPoint");
            go.transform.SetParent(barge.transform, false);
            go.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            horseCargoPoint = go.transform;

            barge.SetActive(HasCarriedHorse);
            return horseCargoPoint;
        }

        private static void CreateBargePart(Transform parent, string partName, PrimitiveType pt, Vector3 pos, Vector3 euler, Vector3 scale, Material mat, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(pt);
            go.name = partName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            if (!keepCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null)
                {
                    if (Application.isPlaying) Destroy(c);
                    else DestroyImmediate(c);
                }
            }
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        private void Disembark()
        {
            if (!occupied || boardedPlayer == null) return;

            Vector3 exitPos = ResolveExitPosition();

            boardedPlayer.transform.SetParent(null, true);
            boardedPlayer.transform.position = exitPos;
            boardedPlayer.transform.localScale = Vector3.one;
            boardedPlayer.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            boardedPlayer.SetBoatRiding(false);

            if (carriedHorse != null)
            {
                Vector3 horsePos = ResolveSafeHorseShorePos(exitPos);
                carriedHorse.DisembarkBoat(horsePos);
                carriedHorse = null;
            }
            if (horseTransportBarge != null) horseTransportBarge.SetActive(false);

            if (boardedCc != null) boardedCc.enabled = true;
            if (hullCollider != null) hullCollider.enabled = true;

            ProceduralSfx.PlayAtPoint("build", transform.position, 0.4f);
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage("Left the boat.", 1.8f);

            boardedPlayer = null;
            boardedCc = null;
            occupied = false;
            boardCooldown = 0.35f;
        }

        private Vector3 ResolveSafeHorseShorePos(Vector3 exitPos)
        {
            Terrain t = Terrain.activeTerrain;
            Vector3[] offsets =
            {
                transform.right * 1.85f,
                -transform.right * 1.85f,
                transform.forward * 1.85f,
                (exitPos - transform.position).normalized * 1.65f
            };
            Vector3 best = exitPos + transform.right * 1.65f;
            float bestH = float.MinValue;
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 candidate = exitPos + offsets[i];
                if (t != null)
                {
                    float h = t.SampleHeight(candidate) + t.transform.position.y;
                    if (h > bestH)
                    {
                        bestH = h;
                        best = new Vector3(candidate.x, Mathf.Max(h + 0.04f, 0.25f), candidate.z);
                    }
                }
            }
            return best;
        }

        private Vector3 ResolveExitPosition()
        {
            Transform exit = exitPoint != null ? exitPoint : transform;
            Vector3 exitPos = exit.position;

            Collider[] hits = Physics.OverlapSphere(transform.position, 6.8f, ~0, QueryTriggerInteraction.Ignore);
            float bestScore = float.MinValue;
            Vector3 best = exitPos;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i];
                if (c == null || c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<FirstPersonPlayerController>() != null) continue;
                if (c.GetComponentInParent<IslandBoatController>() != null) continue;

                Vector3 p = c.ClosestPoint(transform.position + Vector3.up * 0.5f);
                if (p.y < 0.18f) continue;
                float dist = HorizontalDistance(p, transform.position);
                float score = p.y * 2f - dist;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = p + Vector3.up * 0.25f;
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
                    exitPos.y = Mathf.Max(ground + 0.25f, 0.55f);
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

            if (!occupied)
            {
                // Natural water drag coasts unoccupied boat to gentle halt
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, waterDrag * Time.deltaTime);
                currentTurnRate = Mathf.MoveTowards(currentTurnRate, 0f, 6f * Time.deltaTime);
                if (Mathf.Abs(currentSpeed) > 0.08f)
                {
                    AdvanceAlongHeading(currentSpeed * Time.deltaTime);
                }

                UpdateVisualFeedback(0f, 0f, false);
                HandleProximityBoardPrompt();
                return;
            }

            if (boardedPlayer == null) return;

            bool allow = GameStateManager.Instance == null || GameStateManager.Instance.IsGameplayInputAllowed;
            if (!allow)
            {
                UpdateVisualFeedback(0f, 0f, false);
                return;
            }

            if (boardCooldown <= 0f && ReadInteractPressed())
            {
                Disembark();
                return;
            }

            Vector2 move = ReadMove();
            bool boost = ReadBoost();

            float targetSpeed = 0f;
            if (move.y > 0.05f)
            {
                targetSpeed = move.y * moveSpeed * MotorSpeedMultiplier * (boost ? boostMultiplier : 1f);
            }
            else if (move.y < -0.05f)
            {
                targetSpeed = move.y * reverseSpeed * MotorSpeedMultiplier;
            }

            float accel = Mathf.Abs(targetSpeed) > 0.05f ? acceleration : waterDrag;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, accel * Time.deltaTime);

            // Rudder turns smoothly; reverses steering direction naturally when backing up
            float steerSign = currentSpeed < -0.5f ? -1f : 1f;
            float speedScale = Mathf.Lerp(0.55f, 1.0f, Mathf.Clamp01(Mathf.Abs(currentSpeed) / moveSpeed));
            float targetTurn = move.x * turnSpeed * speedScale * steerSign;
            currentTurnRate = Mathf.Lerp(currentTurnRate, targetTurn, Time.deltaTime * 6.5f);
            Quaternion prevRot = transform.rotation;
            transform.Rotate(0f, currentTurnRate * Time.deltaTime, 0f, Space.World);
            if (!IsBoatHullClear(transform.position, transform.forward, out Vector3 rotPush))
            {
                // Keep turning from clipping the bow into the island or docks
                Vector3 pushed = transform.position + rotPush * (Time.deltaTime * 3.5f);
                pushed.y = waterSurfaceY;
                if (IsBoatHullClear(pushed, transform.forward, out _))
                {
                    transform.position = pushed;
                }
                else
                {
                    transform.rotation = prevRot;
                }
            }

            if (Mathf.Abs(currentSpeed) > 0.02f)
            {
                AdvanceAlongHeading(currentSpeed * Time.deltaTime);
            }

            float speedNorm = Mathf.Clamp(currentSpeed / (moveSpeed * boostMultiplier), -0.5f, 1f);
            float turnNorm = Mathf.Clamp(currentTurnRate / Mathf.Max(1f, turnSpeed), -1f, 1f);
            UpdateVisualFeedback(speedNorm, turnNorm, boost && currentSpeed > 1f);

            // Bow water spray + soft wake splash tick when moving fast
            if (Mathf.Abs(currentSpeed) > 2.6f)
            {
                wakeSplashTimer -= Time.deltaTime;
                if (wakeSplashTimer <= 0f)
                {
                    wakeSplashTimer = boost ? 0.24f : 0.44f;
                    ProceduralSfx.PlayAtPoint("sword_swing", transform.position, boost ? 0.22f : 0.11f);
                    Vector3 bowPos = transform.position + transform.forward * 1.85f + Vector3.up * 0.08f;
                    ProceduralVfxFactory.SpawnWaterSplash(bowPos, boost ? 0.88f : 0.55f);
                }
            }

            if (seatPoint != null && boardedPlayer.transform.parent == seatPoint)
            {
                boardedPlayer.transform.localPosition = Vector3.zero;
            }
            else if (seatPoint != null)
            {
                boardedPlayer.transform.position = seatPoint.position;
            }
        }

        private void AdvanceAlongHeading(float stepDist)
        {
            Vector3 forwardDir = transform.forward;
            forwardDir.y = 0f;
            if (forwardDir.sqrMagnitude < 0.0001f) forwardDir = Vector3.forward;
            forwardDir.Normalize();

            Vector3 next = transform.position + forwardDir * stepDist;
            next.y = waterSurfaceY;

            if (!IsBoatHullClear(next, forwardDir, out Vector3 pushOut))
            {
                float[] angles = { 24f, -24f, 48f, -48f, 72f, -72f, 92f, -92f };
                bool slid = false;
                for (int i = 0; i < angles.Length; i++)
                {
                    Vector3 altDir = Quaternion.Euler(0f, angles[i], 0f) * forwardDir;
                    Vector3 candidate = transform.position + altDir * (stepDist * 0.72f);
                    candidate.y = waterSurfaceY;
                    if (IsBoatHullClear(candidate, forwardDir, out _))
                    {
                        next = candidate;
                        slid = true;
                        break;
                    }
                }

                if (!slid)
                {
                    Vector3 rescue = transform.position + pushOut * Mathf.Max(0.08f, Mathf.Abs(stepDist));
                    rescue.y = waterSurfaceY;
                    next = IsBoatHullClear(rescue, forwardDir, out _) ? rescue : transform.position;
                    currentSpeed *= 0.20f;
                }
            }

            next.x = Mathf.Clamp(next.x, -worldHalfLimit, worldHalfLimit);
            next.z = Mathf.Clamp(next.z, -worldHalfLimit, worldHalfLimit);
            next.y = waterSurfaceY;
            transform.position = next;
        }

        private bool IsBoatHullClear(Vector3 center, Vector3 forward, out Vector3 outwardPush)
        {
            outwardPush = Vector3.zero;
            if (Mathf.Abs(center.x) > worldHalfLimit || Mathf.Abs(center.z) > worldHalfLimit)
            {
                outwardPush = (-center).normalized;
                outwardPush.y = 0f;
                return false;
            }

            Vector3 fwd = new Vector3(forward.x, 0f, forward.z).normalized;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

            // Check full 4.4m x 2.1m boat hull footprint against shallow island terrain
            Terrain t = Terrain.activeTerrain;
            if (t != null)
            {
                Vector3[] hullPoints =
                {
                    center,
                    center + fwd * 2.30f,
                    center + fwd * 1.25f,
                    center + fwd * 1.55f + right * 0.95f,
                    center + fwd * 1.55f - right * 0.95f,
                    center + right * 1.05f,
                    center - right * 1.05f,
                    center - fwd * 2.15f,
                    center - fwd * 1.55f + right * 0.95f,
                    center - fwd * 1.55f - right * 0.95f
                };

                bool grounded = false;
                Vector3 accum = Vector3.zero;
                for (int i = 0; i < hullPoints.Length; i++)
                {
                    float g = t.SampleHeight(hullPoints[i]) + t.transform.position.y;
                    if (g > maxGroundDriveHeight)
                    {
                        grounded = true;
                        Vector3 away = center - hullPoints[i];
                        away.y = 0f;
                        accum += away.sqrMagnitude > 0.001f ? away.normalized : -fwd;
                    }
                }

                if (grounded)
                {
                    outwardPush = accum.sqrMagnitude > 0.001f ? accum.normalized : -fwd;
                    return false;
                }
            }

            // Also prevent boat hull from intersecting solid piers, rocks, docks, bridge pilings, or buildings
            Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
            Collider[] cols = Physics.OverlapBox(
                center + Vector3.up * 0.65f,
                new Vector3(1.02f, 0.72f, 2.20f),
                rot,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < cols.Length; i++)
            {
                Collider c = cols[i];
                if (c == null) continue;
                if (c is TerrainCollider) continue;
                if (c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<FirstPersonPlayerController>() != null) continue;
                if (c.GetComponentInParent<SeaFishSchool>() != null) continue;
                string n = c.gameObject.name;
                if (n.Contains("Ocean") || n.Contains("Water") || n.Contains("Seabed")) continue;

                Vector3 closest = c.ClosestPoint(center + Vector3.up * 0.65f);
                Vector3 away = center - closest;
                away.y = 0f;
                outwardPush = away.sqrMagnitude > 0.001f ? away.normalized : -fwd;
                return false;
            }

            return true;
        }

        private void UpdateVisualFeedback(float speedNorm, float turnNorm, bool boosting)
        {
            bobPhase += Time.deltaTime * (bobSpeed + Mathf.Abs(speedNorm) * 1.4f);

            if (wakeTrail != null)
            {
                wakeTrail.emitting = Mathf.Abs(currentSpeed) > 1.2f;
                wakeTrail.startWidth = boosting ? 1.45f : 1.0f;
            }

            if (visualRoot == null) return;

            float waveBob = Mathf.Sin(bobPhase) * bobAmp;
            float waveRoll = Mathf.Sin(bobPhase * 0.7f) * 1.5f;
            float turnRoll = -turnNorm * 8.0f;
            float bowPitch = -speedNorm * (boosting ? 6.5f : 3.8f) + waveBob * 12f;

            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, visualBaseLocalPos + new Vector3(0f, waveBob, 0f), Time.deltaTime * 10f);
            Quaternion targetLocalRot = visualBaseLocalRot * Quaternion.Euler(bowPitch, 0f, waveRoll + turnRoll);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetLocalRot, Time.deltaTime * 8.5f);

            if (horseTransportBarge != null && horseTransportBarge.activeSelf)
            {
                float bargeBob = Mathf.Sin(bobPhase - 0.8f) * (bobAmp * 0.75f);
                float bargeRoll = Mathf.Sin((bobPhase - 0.8f) * 0.7f) * 1.1f;
                horseTransportBarge.transform.localPosition = new Vector3(0f, 0.04f + bargeBob, -4.15f);
                horseTransportBarge.transform.localRotation = Quaternion.Euler(0f, 0f, bargeRoll);
            }
        }

        private void HandleProximityBoardPrompt()
        {
            if (occupied) return;

            if (cachedPlayerRef == null && Time.unscaledTime >= nextRefLookupTime)
            {
                nextRefLookupTime = Time.unscaledTime + 1.0f;
                cachedPlayerRef = FindAnyObjectByType<FirstPersonPlayerController>();
                cachedTrackerRef = FindAnyObjectByType<ObjectiveTracker>();
            }
            FirstPersonPlayerController pc = cachedPlayerRef;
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
                    if (interactor != null && !interactor.HasTarget)
                    {
                        cachedTrackerRef?.ShowTransientMessage("Press [E] to board the boat", 1.4f);
                    }
                }
            }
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
}
