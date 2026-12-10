using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Plays the Chapter 1 Airplane Crash Opening Cinematic powered by the Zero Fighter aircraft asset:
    /// Instant visible ocean flyover -> starboard engine electrical fire & smoke trail -> cockpit emergency strobe & shake
    /// -> spiral barrel-roll surf impact, fiery sand-skid slide across West Beach, multi-stage explosion & shockwaves
    /// -> wake up seamlessly beside the grounded, smoldering Zero Fighter wreckage.
    /// Drives Camera.main directly (no fragile un-configured Cinemachine priority ties) and resets state cleanly on OnDisable
    /// so Play Mode always works smoothly even with Domain Reload disabled.
    /// </summary>
    public class AirplaneCrashDirector : MonoBehaviour
    {
        public static AirplaneCrashDirector Instance { get; private set; }
        public static bool SkipCrashOnNextReload { get; set; }

        [SerializeField] private bool playOnNewCampaignStart = true;
        [SerializeField] private GameObject zeroFighterPrefab;

        private GameObject cinemaUiRoot;
        private Image fadeOverlay;
        private Text subtitleText;
        private Text skipHintText;

        private GameObject planeRoot;
        private Light cockpitWarningLight;
        private Light cockpitDomeLight;
        private Transform propellerSpinTransform;
        private Transform engineSmokePoint;
        private Transform wingTipL;
        private Transform wingTipR;

        private Camera mainCam;
        private AudioSource ambientSource;

        private bool playing;
        private bool skipRequested;

        public bool IsPlaying => playing;

        public void SetZeroFighterPrefab(GameObject prefab)
        {
            if (prefab != null) zeroFighterPrefab = prefab;
        }

        public static AirplaneCrashDirector EnsureInScene()
        {
            if (Instance != null) return Instance;
            AirplaneCrashDirector existing = FindAnyObjectByType<AirplaneCrashDirector>();
            if (existing != null) { Instance = existing; return existing; }

            GameObject go = new GameObject("AirplaneCrashDirector");
            return go.AddComponent<AirplaneCrashDirector>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
            SkipCrashOnNextReload = false;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            playing = false;
            skipRequested = false;
        }

        private void OnDisable()
        {
            playing = false;
            skipRequested = false;
            if (ambientSource != null && ambientSource.isPlaying) ambientSource.Stop();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            if (!playOnNewCampaignStart) return;
            CampaignStoryManager story = CampaignStoryManager.EnsureInScene();
            bool skip = SkipCrashOnNextReload;
            SkipCrashOnNextReload = false;

            if (!skip)
            {
                PlayCrashSequence();
            }
            else
            {
                story.CrashCinematicCompleted = true;
                EnsurePersistentBeachWreckage();
            }
        }

        private void Update()
        {
            if (!playing) return;

            bool skip = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            {
                skip = true;
            }
#endif
            if (skip) skipRequested = true;
        }

        public void PlayCrashSequence()
        {
            if (playing) return;
            StopAllCoroutines();
            StartCoroutine(CrashRoutine());
        }

        private IEnumerator CrashRoutine()
        {
            playing = true;
            skipRequested = false;
            Time.timeScale = 1f;

            GameStateManager.Instance?.EnterCinematic();
            FirstPersonPlayerController player = FindAnyObjectByType<FirstPersonPlayerController>();
            SurvivalSwordController sword = player != null ? player.GetComponentInChildren<SurvivalSwordController>(true) : null;
            FirearmController gun = player != null ? player.GetComponentInChildren<FirearmController>(true) : null;

            // Hide held viewmodel weapons from camera during cutscene
            gun?.EquipRifle(false);
            sword?.SetSuppressedByRifle(true);

            mainCam = player != null ? player.GetComponentInChildren<Camera>(true) : Camera.main;
            if (mainCam == null) mainCam = Camera.main;

            Transform origCamParent = mainCam != null ? mainCam.transform.parent : null;
            Vector3 origCamLocalPos = mainCam != null ? mainCam.transform.localPosition : Vector3.zero;
            Quaternion origCamLocalRot = mainCam != null ? mainCam.transform.localRotation : Quaternion.identity;

            Behaviour brainComp = null;
            if (mainCam != null)
            {
                mainCam.gameObject.SetActive(true);
                mainCam.enabled = true;
                mainCam.fieldOfView = 62f;
                brainComp = mainCam.GetComponent("CinemachineBrain") as Behaviour;
                if (brainComp != null) brainComp.enabled = false;
                mainCam.transform.SetParent(null, true);
            }

            BuildCinemaUi();
            BuildAircraftRig();
            PlayProceduralPlaneAudio();

            float touchGroundY = SampleGroundY(new Vector3(-44f, 0f, 9f));
            float beachGroundY = SampleGroundY(new Vector3(-35f, 0f, 14f));
            Vector3 startFlightPos = new Vector3(-200f, 52f, -45f);
            Vector3 midFlightPos = new Vector3(-135f, 38f, -24f);
            Vector3 touchPoint = new Vector3(-44f, Mathf.Max(1.4f, touchGroundY + 1.8f), 9f);
            Vector3 crashPoint = new Vector3(-35f, Mathf.Max(1.2f, beachGroundY + 1.35f), 14f);

            planeRoot.transform.position = startFlightPos;
            planeRoot.transform.rotation = Quaternion.LookRotation((midFlightPos - startFlightPos).normalized, Vector3.up);

            // Position camera immediately so even before fade-in finishes, it frames the plane cleanly over the ocean!
            PositionCameraWorld(
                startFlightPos + planeRoot.transform.TransformDirection(new Vector3(-15f, 5.5f, 15f)),
                startFlightPos + planeRoot.transform.forward * 2f);

            // 1. Crisp quick fade-in onto wide Pacific Zero Fighter flight (never hangs on black)
            SetFade(0.35f);
            SetSubtitle("Pacific Recon Flight — Approaching Uncharted Archipelago...");
            yield return FadeRoutine(0.35f, 0f, 0.45f);

            // 2. Wide ocean flyover with spinning prop & wingtip contrails
            float t = 0f;
            float smokeTick = 0f;
            while (t < 2.8f && !skipRequested)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                t += dt;
                float u = t / 2.8f;
                planeRoot.transform.position = Vector3.Lerp(startFlightPos, midFlightPos, u);
                planeRoot.transform.Rotate(0f, 0f, Mathf.Sin(t * 1.6f) * 6f * dt, Space.Self);
                SpinPropeller(2600f, dt);

                Vector3 camGoal = planeRoot.transform.position + planeRoot.transform.TransformDirection(new Vector3(-15.5f, 5.2f, 15.5f));
                AimCameraSmooth(camGoal, planeRoot.transform.position + planeRoot.transform.forward * 2f, dt, 10f);

                smokeTick -= dt;
                if (smokeTick <= 0f)
                {
                    smokeTick = 0.14f;
                    SpawnWingtipContrails();
                }
                yield return null;
            }

            // 3. Exterior wing/engine shot — electrical surge + turbine fire & thick smoke trail
            if (!skipRequested)
            {
                SetSubtitle("PILOT: \"Electrical interference! Oil pressure dropping — starboard cowl is on fire!\"");
                Vector3 sparkPos = engineSmokePoint != null ? engineSmokePoint.position : planeRoot.transform.position;
                ProceduralVfxFactory.SpawnElectricArcBurst(sparkPos);
                ProceduralVfxFactory.SpawnFireIgnitionFlash(sparkPos, 0.95f);
                ProceduralSfx.PlayAtPoint("cable_connect", sparkPos, 0.85f);

                t = 0f;
                smokeTick = 0f;
                while (t < 2.6f && !skipRequested)
                {
                    float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    t += dt;
                    planeRoot.transform.position += planeRoot.transform.forward * (18f * dt);
                    planeRoot.transform.Rotate(0f, 0f, Mathf.Sin(t * 9.5f) * 14f * dt, Space.Self);
                    SpinPropeller(1100f, dt);

                    Vector3 ep = engineSmokePoint != null ? engineSmokePoint.position : planeRoot.transform.position;
                    Vector3 camGoal = planeRoot.transform.position + planeRoot.transform.TransformDirection(new Vector3(7.2f, 2.1f, 3.2f));
                    AimCameraSmooth(camGoal, ep, dt, 14f);

                    smokeTick -= dt;
                    if (smokeTick <= 0f)
                    {
                        smokeTick = 0.07f;
                        ProceduralVfxFactory.SpawnBurst("VFX_ZeroEngineSmoke", ep,
                            new Color(0.18f, 0.16f, 0.16f, 0.92f), new Color(1f, 0.48f, 0.12f, 0.85f),
                            count: 10, minSpeed: 1.5f, maxSpeed: 4.8f, minSize: 0.42f, maxSize: 0.95f, lifetime: 1.0f, gravity: -0.28f, radius: 0.25f, additive: false);
                        if (Random.value < 0.35f) ProceduralVfxFactory.SpawnElectricArcBurst(ep);
                    }
                    yield return null;
                }
            }

            // 4. Cockpit over-the-nose panic shot — flashing red warning strobe, alarm & violent shaking
            if (!skipRequested)
            {
                SetSubtitle("EMERGENCY ALARM: \"ENGINE FAILURE — MAYDAY! BRACE FOR IMPACT!\"");
                t = 0f;
                float alarmTick = 0f;
                while (t < 2.5f && !skipRequested)
                {
                    float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    t += dt;
                    alarmTick -= dt;
                    if (alarmTick <= 0f)
                    {
                        alarmTick = 0.48f;
                        ProceduralSfx.PlayAtPoint("radio_beep", planeRoot.transform.position, 0.72f);
                    }

                    if (cockpitWarningLight != null) cockpitWarningLight.enabled = Mathf.PingPong(t * 8f, 1f) > 0.3f;
                    if (cockpitDomeLight != null) cockpitDomeLight.intensity = Random.value > 0.28f ? Random.Range(0.25f, 2.5f) : 0.05f;

                    planeRoot.transform.position += planeRoot.transform.forward * (20f * dt);
                    planeRoot.transform.Rotate(10f * dt, 0f, Mathf.Sin(t * 7f) * 28f * dt, Space.Self);
                    SpinPropeller(420f, dt);

                    Vector3 camGoal = planeRoot.transform.position + planeRoot.transform.TransformDirection(new Vector3(0f, 1.55f, -1.75f)) + Random.insideUnitSphere * 0.05f;
                    Vector3 lookGoal = planeRoot.transform.position + planeRoot.transform.forward * 14f + Vector3.down * 2.5f;
                    PositionCameraWorld(camGoal, lookGoal);
                    yield return null;
                }
            }

            // 5. Exterior spiral dive -> beach surf touchdown -> fiery sand-skid slide across open West Beach landing pad
            if (!skipRequested)
            {
                SetSubtitle("");
                Vector3 diveStart = planeRoot.transform.position;
                Vector3 flatDir = crashPoint - diveStart;
                flatDir.y = 0f;
                Quaternion diveRollRot = Quaternion.LookRotation(flatDir.sqrMagnitude > 0.1f ? flatDir.normalized : Vector3.forward, Vector3.up) * Quaternion.Euler(22f, 6f, -38f);
                Quaternion touchDownRot = Quaternion.LookRotation(flatDir.sqrMagnitude > 0.1f ? flatDir.normalized : Vector3.forward, Vector3.up) * Quaternion.Euler(-6f, 32f, 14f);

                Vector3 diveCamAnchor = new Vector3(-52f, beachGroundY + 11.5f, 25f);

                t = 0f;
                float fxTick = 0f;
                while (t < 1.35f && !skipRequested)
                {
                    float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    t += dt;
                    float u = t / 1.35f;
                    Vector3 pos = Vector3.Lerp(diveStart, touchPoint, u * u);
                    float safeFloor = SampleGroundY(pos) + 1.9f;
                    if (pos.y < safeFloor) pos.y = safeFloor;
                    planeRoot.transform.position = pos;

                    planeRoot.transform.rotation = Quaternion.Slerp(planeRoot.transform.rotation, diveRollRot, dt * 4.5f);
                    SpinPropeller(640f, dt);
                    PositionCameraWorld(diveCamAnchor, pos + Vector3.up * 0.8f);

                    fxTick -= dt;
                    if (fxTick <= 0f)
                    {
                        fxTick = 0.06f;
                        ProceduralVfxFactory.SpawnFireIgnitionFlash(pos, 1.35f);
                        ProceduralVfxFactory.SpawnBurst("VFX_DiveTrailSmoke", pos,
                            new Color(0.18f, 0.16f, 0.16f, 0.92f), new Color(1f, 0.45f, 0.10f, 0.85f),
                            count: 10, minSpeed: 1.2f, maxSpeed: 4.2f, minSize: 0.7f, maxSize: 1.45f, lifetime: 1.2f, gravity: -0.25f, radius: 0.45f);
                        if (Random.value < 0.45f) ProceduralVfxFactory.SpawnElectricArcBurst(pos);
                    }
                    yield return null;
                }

                ProceduralVfxFactory.SpawnWoodDustBurst(touchPoint);
                ProceduralVfxFactory.SpawnMiningSparks(touchPoint, new Color(1f, 0.72f, 0.25f, 1f));
                ProceduralVfxFactory.SpawnFireIgnitionFlash(touchPoint, 2.4f);
                ProceduralSfx.PlayAtPoint("crate_break", touchPoint, 0.95f);

                t = 0f;
                fxTick = 0f;
                while (t < 0.80f && !skipRequested)
                {
                    float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    t += dt;
                    float u = Mathf.Clamp01(t / 0.80f);
                    float decel = 1f - (1f - u) * (1f - u);
                    Vector3 pos = Vector3.Lerp(touchPoint, crashPoint, decel);
                    pos.y = SampleGroundY(pos) + Mathf.Lerp(1.55f, 1.25f, decel);
                    planeRoot.transform.position = pos;
                    planeRoot.transform.rotation = Quaternion.Slerp(planeRoot.transform.rotation, touchDownRot, dt * 6.5f);
                    PositionCameraWorld(diveCamAnchor, pos + Vector3.up * 0.6f);

                    fxTick -= dt;
                    if (fxTick <= 0f)
                    {
                        fxTick = 0.06f;
                        ProceduralVfxFactory.SpawnWoodDustBurst(pos - Vector3.up * 0.4f);
                        ProceduralVfxFactory.SpawnMiningSparks(pos, new Color(1f, 0.55f, 0.16f, 1f));
                    }
                    yield return null;
                }

                TriggerExplosionSequence(crashPoint);

                for (int i = 0; i < 16 && !skipRequested; i++)
                {
                    PositionCameraWorld(diveCamAnchor + Random.insideUnitSphere * 0.75f, crashPoint + Vector3.up * 0.8f);
                    yield return new WaitForSecondsRealtime(0.03f);
                }
            }

            yield return FadeRoutine(0f, 1f, 0.55f);
            if (ambientSource != null) ambientSource.Stop();

            CleanupCinematicObjects();
            EnsurePersistentBeachWreckage();

            if (mainCam != null)
            {
                if (origCamParent != null) mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.localPosition = origCamLocalPos;
                mainCam.transform.localRotation = origCamLocalRot;
                mainCam.fieldOfView = 72f;
            }

            // Restore Sword cleanly ONLY now that the player is waking up on the beach!
            sword?.SetSuppressedByRifle(false);

            if (player != null)
            {
                player.SetLookAngles(-24f, 6f); // Face toward the smoldering beach wreck!
            }

            CampaignStoryManager story = CampaignStoryManager.EnsureInScene();
            story.CrashCinematicCompleted = true;
            story.SetChapter(CampaignChapter.Ch1_TheCrash, showSplash: false);

            GameStateManager.Instance?.ExitCinematic(GameState.Exploring);

            SetSubtitle("SURVIVOR: \"I need to get out of here. Is anybody alive? What happened to the plane?\"");
            yield return FadeRoutine(1f, 0f, 1.0f);
            yield return new WaitForSecondsRealtime(2.0f);

            if (cinemaUiRoot != null) Destroy(cinemaUiRoot);

            GameHUD hud = FindAnyObjectByType<GameHUD>();
            hud?.ShowChapterBanner(story.GetChapterTitle(CampaignChapter.Ch1_TheCrash), story.GetCurrentObjectiveHint());
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                "Explore your crashed Zero Fighter, break crates, read Log #1, and meet Harbor Master Nolant [E].", 4.0f);

            playing = false;
        }

        private void PositionCameraWorld(Vector3 worldPos, Vector3 lookTarget)
        {
            if (mainCam == null) return;
            mainCam.transform.position = worldPos;
            Vector3 d = lookTarget - worldPos;
            if (d.sqrMagnitude > 0.001f)
            {
                mainCam.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            }
        }

        private void AimCameraSmooth(Vector3 worldGoal, Vector3 lookTarget, float dt, float followSpeed)
        {
            if (mainCam == null) return;
            mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, worldGoal, Mathf.Clamp01(dt * followSpeed));
            Vector3 d = lookTarget - mainCam.transform.position;
            if (d.sqrMagnitude > 0.001f)
            {
                Quaternion q = Quaternion.LookRotation(d.normalized, Vector3.up);
                mainCam.transform.rotation = Quaternion.Slerp(mainCam.transform.rotation, q, Mathf.Clamp01(dt * (followSpeed * 1.25f)));
            }
        }

        private void TriggerExplosionSequence(Vector3 crashPoint)
        {
            ProceduralVfxFactory.SpawnFireIgnitionFlash(crashPoint, 4.4f);
            ProceduralVfxFactory.SpawnFireIgnitionFlash(crashPoint + Vector3.up * 1.4f, 3.2f);
            ProceduralVfxFactory.SpawnShockwaveRing("VFX_CrashShockwaveOuter", crashPoint,
                new Color(1f, 0.56f, 0.14f, 1f), new Color(0.28f, 0.24f, 0.22f, 0.85f), speed: 14f, size: 0.9f);
            ProceduralVfxFactory.SpawnShockwaveRing("VFX_CrashShockwaveCore", crashPoint + Vector3.up * 0.5f,
                new Color(1f, 0.92f, 0.55f, 1f), new Color(1f, 0.35f, 0.08f, 0.9f), speed: 9f, size: 0.65f);

            ProceduralVfxFactory.SpawnBurst("VFX_ExplosionCloud", crashPoint + Vector3.up * 0.8f,
                new Color(0.18f, 0.16f, 0.15f, 0.95f), new Color(0.35f, 0.30f, 0.26f, 0.65f),
                count: 34, minSpeed: 2.2f, maxSpeed: 8.5f, minSize: 1.2f, maxSize: 2.7f, lifetime: 2.2f, gravity: -0.45f, radius: 1.5f, additive: false);

            ProceduralVfxFactory.SpawnBurst("VFX_ExplosionSparks", crashPoint + Vector3.up * 0.6f,
                new Color(1f, 0.88f, 0.35f, 1f), new Color(1f, 0.32f, 0.06f, 0.9f),
                count: 38, minSpeed: 6f, maxSpeed: 17f, minSize: 0.12f, maxSize: 0.32f, lifetime: 1.4f, gravity: 2.2f, radius: 0.9f, additive: true);

            ProceduralVfxFactory.SpawnWoodDustBurst(crashPoint);
            ProceduralSfx.PlayAtPoint("crate_break", crashPoint, 1.0f);
            SpawnCrashDebrisChunks(crashPoint);

            GameObject flashLight = new GameObject("ExplosionFlashLight");
            flashLight.transform.position = crashPoint + Vector3.up * 2.2f;
            Light lt = flashLight.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1f, 0.62f, 0.18f);
            lt.range = 34f;
            lt.intensity = 15f;
            lt.shadows = LightShadows.None;
            Destroy(flashLight, 1.2f);
        }

        private void SpinPropeller(float degPerSec, float dt)
        {
            if (propellerSpinTransform != null)
            {
                propellerSpinTransform.Rotate(0f, 0f, degPerSec * dt, Space.Self);
            }
        }

        private void SpawnWingtipContrails()
        {
            if (wingTipL != null)
            {
                ProceduralVfxFactory.SpawnBurst("VFX_WingTrailL", wingTipL.position,
                    new Color(0.85f, 0.92f, 1f, 0.45f), new Color(0.85f, 0.92f, 1f, 0.05f),
                    count: 4, minSpeed: 0.2f, maxSpeed: 0.8f, minSize: 0.16f, maxSize: 0.32f, lifetime: 0.6f, gravity: 0f, radius: 0.08f, additive: true);
            }
            if (wingTipR != null)
            {
                ProceduralVfxFactory.SpawnBurst("VFX_WingTrailR", wingTipR.position,
                    new Color(0.85f, 0.92f, 1f, 0.45f), new Color(0.85f, 0.92f, 1f, 0.05f),
                    count: 4, minSpeed: 0.2f, maxSpeed: 0.8f, minSize: 0.16f, maxSize: 0.32f, lifetime: 0.6f, gravity: 0f, radius: 0.08f, additive: true);
            }
        }

        private IEnumerator FadeRoutine(float from, float to, float duration)
        {
            float e = 0f;
            while (e < duration && !skipRequested)
            {
                e += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                SetFade(Mathf.Lerp(from, to, Mathf.Clamp01(e / Mathf.Max(0.01f, duration))));
                yield return null;
            }
            SetFade(to);
        }

        private void SetFade(float a)
        {
            if (fadeOverlay != null) fadeOverlay.color = new Color(0f, 0f, 0f, Mathf.Clamp01(a));
        }

        private void SetSubtitle(string txt)
        {
            if (subtitleText != null) subtitleText.text = txt ?? string.Empty;
        }

        private void BuildCinemaUi()
        {
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject cGo = new GameObject("CinemaCanvas");
                canvas = cGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                cGo.AddComponent<CanvasScaler>();
            }

            cinemaUiRoot = new GameObject("AirplaneCrashCinemaUI");
            cinemaUiRoot.transform.SetParent(canvas.transform, false);
            RectTransform rt = cinemaUiRoot.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            cinemaUiRoot.transform.SetAsLastSibling();

            GameObject fGo = new GameObject("FadeOverlay");
            fGo.transform.SetParent(cinemaUiRoot.transform, false);
            RectTransform fRt = fGo.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one; fRt.offsetMin = fRt.offsetMax = Vector2.zero;
            fadeOverlay = fGo.AddComponent<Image>();
            fadeOverlay.color = Color.black;
            fadeOverlay.raycastTarget = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject sGo = new GameObject("Subtitle");
            sGo.transform.SetParent(cinemaUiRoot.transform, false);
            RectTransform sRt = sGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.10f, 0.06f); sRt.anchorMax = new Vector2(0.90f, 0.16f);
            sRt.offsetMin = sRt.offsetMax = Vector2.zero;
            subtitleText = sGo.AddComponent<Text>();
            subtitleText.font = font; subtitleText.fontSize = 20; subtitleText.fontStyle = FontStyle.Bold;
            subtitleText.color = new Color(1f, 0.94f, 0.78f);
            subtitleText.alignment = TextAnchor.MiddleCenter;
            subtitleText.raycastTarget = false;

            GameObject kGo = new GameObject("SkipHint");
            kGo.transform.SetParent(cinemaUiRoot.transform, false);
            RectTransform kRt = kGo.AddComponent<RectTransform>();
            kRt.anchorMin = new Vector2(0.72f, 0.92f); kRt.anchorMax = new Vector2(0.98f, 0.97f);
            kRt.offsetMin = kRt.offsetMax = Vector2.zero;
            skipHintText = kGo.AddComponent<Text>();
            skipHintText.font = font; skipHintText.fontSize = 14;
            skipHintText.color = new Color(0.8f, 0.85f, 0.9f, 0.75f);
            skipHintText.alignment = TextAnchor.MiddleRight;
            skipHintText.text = "[Space / Enter] Skip Cinematic";
            skipHintText.raycastTarget = false;
        }

        private void BuildAircraftRig()
        {
            planeRoot = new GameObject("Crash_ZeroFighterPlane");
            if (zeroFighterPrefab != null)
            {
                GameObject model = Instantiate(zeroFighterPrefab, planeRoot.transform, false);
                model.name = "ZeroFighterModel";
                model.transform.localScale = Vector3.one * 1.95f;
                StripZeroThirdPartyComponents(model);
                EnsureUrpMaterialsRuntime(model);
                DisableLandingGearParts(model.transform);

                propellerSpinTransform = FindChildByName(model.transform, "Propeller");
                if (propellerSpinTransform != null)
                {
                    engineSmokePoint = propellerSpinTransform;
                }
                else
                {
                    GameObject ep = new GameObject("EngineSmokePoint");
                    ep.transform.SetParent(planeRoot.transform, false);
                    ep.transform.localPosition = new Vector3(0f, 0.25f, 3.2f);
                    engineSmokePoint = ep.transform;
                }
            }
            else
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material bodyMat = new Material(s); bodyMat.color = new Color(0.75f, 0.78f, 0.72f);
                GameObject fus = MakePart("Fuselage", PrimitiveType.Capsule, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(1.6f, 5.2f, 1.6f), bodyMat);
                MakePart("Wings", PrimitiveType.Cube, new Vector3(0f, -0.2f, 0.4f), Vector3.zero, new Vector3(12f, 0.2f, 2.2f), bodyMat);
                propellerSpinTransform = MakePart("Propeller", PrimitiveType.Cube, new Vector3(0f, 0f, 5.4f), Vector3.zero, new Vector3(2.4f, 0.16f, 0.12f), bodyMat).transform;
                engineSmokePoint = fus.transform;
            }

            wingTipL = new GameObject("WingTipL").transform;
            wingTipL.SetParent(planeRoot.transform, false);
            wingTipL.localPosition = new Vector3(-5.8f, 0.1f, 0.2f);
            wingTipR = new GameObject("WingTipR").transform;
            wingTipR.SetParent(planeRoot.transform, false);
            wingTipR.localPosition = new Vector3(5.8f, 0.1f, 0.2f);
        }

        private GameObject MakePart(string n, PrimitiveType pt, Vector3 lp, Vector3 le, Vector3 ls, Material mat, Transform parentOverride = null)
        {
            GameObject go = GameObject.CreatePrimitive(pt);
            go.name = n;
            go.transform.SetParent(parentOverride ?? planeRoot.transform, false);
            go.transform.localPosition = lp;
            go.transform.localRotation = Quaternion.Euler(le);
            go.transform.localScale = ls;
            Collider c = go.GetComponent<Collider>(); if (c != null) Destroy(c);
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private void PlayProceduralPlaneAudio()
        {
            ambientSource = gameObject.AddComponent<AudioSource>();
            ambientSource.loop = true;
            ambientSource.spatialBlend = 0f;
            ambientSource.volume = 0.26f;

            int sr = 22050;
            int len = sr * 2;
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float engine = Mathf.Sin(t * 2f * Mathf.PI * 72f) * 0.45f + Mathf.Sin(t * 2f * Mathf.PI * 108f) * 0.25f;
                float noise = (Mathf.PerlinNoise(t * 42f, 1.7f) * 2f - 1f) * 0.35f;
                data[i] = Mathf.Clamp((engine + noise) * 0.55f, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("ZeroEngineLoop", len, 1, sr, false);
            clip.SetData(data, 0);
            ambientSource.clip = clip;
            ambientSource.Play();
        }

        private static void SpawnCrashDebrisChunks(Vector3 crashPos)
        {
            for (int i = 0; i < 12; i++)
            {
                GameObject chunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chunk.name = "CrashDebrisTemp";
                Collider c = chunk.GetComponent<Collider>(); if (c != null) Destroy(c);
                chunk.transform.position = crashPos + Vector3.up * 0.8f + Random.insideUnitSphere * 1.4f;
                chunk.transform.localScale = new Vector3(Random.Range(0.4f, 1.3f), 0.16f, Random.Range(0.4f, 1.0f));
                Rigidbody rb = chunk.AddComponent<Rigidbody>();
                rb.AddForce(new Vector3(Random.Range(-10f, 10f), Random.Range(7f, 15f), Random.Range(-10f, 10f)), ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 9f, ForceMode.Impulse);
                Destroy(chunk, 4.5f);
            }
        }

        private void EnsurePersistentBeachWreckage()
        {
            if (GameObject.Find("AirplaneCrashWreckage") != null) return;

            Vector3 wreckXZ = new Vector3(-35f, 0f, 14f);
            ClearStrayFoliageAroundCrashSite(wreckXZ, 10.2f);

            GameObject wreck = new GameObject("AirplaneCrashWreckage");
            float wy = SampleGroundY(wreckXZ);
            Vector3 slopeNormal = SampleGroundNormal(wreckXZ);
            Quaternion baseYaw = Quaternion.Euler(0f, 48f, 0f);
            Quaternion slopeAlign = Quaternion.FromToRotation(Vector3.up, slopeNormal);
            // Gentle 6-degree nose-down & wing tilt aligned to terrain slope so fuselage belly embeds solidly without wingtips lifting it
            wreck.transform.position = new Vector3(wreckXZ.x, wy - 0.35f, wreckXZ.z);
            wreck.transform.rotation = slopeAlign * baseYaw * Quaternion.Euler(6f, 0f, -6f);

            GameObject plane = null;
            if (zeroFighterPrefab != null)
            {
                plane = Instantiate(zeroFighterPrefab, wreck.transform, false);
                plane.name = "Crashed_ZeroFighter";
                plane.transform.localScale = Vector3.one * 1.55f;
                StripZeroThirdPartyComponents(plane);
                EnsureUrpMaterialsRuntime(plane);
                DisableLandingGearParts(plane.transform);
                Physics.SyncTransforms();

                // Compute exact lowest world-space vertex across Body & Wings (excluding Propeller/Guard)
                // and compare against min ground Y across fuselage footprint so the belly embeds solidly into sand.
                float lowestVertY = ComputeLowestActiveMeshVertexY(plane);
                Vector3 fDir = wreck.transform.forward;
                float gCenter = SampleGroundY(wreckXZ);
                float gNose = SampleGroundY(wreckXZ + fDir * 3.5f);
                float gTail = SampleGroundY(wreckXZ - fDir * 3.5f);
                float bellyGroundY = Mathf.Min(gCenter, Mathf.Min(gNose, gTail));
                float sinkDelta = (bellyGroundY - 0.58f) - lowestVertY;
                wreck.transform.position += new Vector3(0f, sinkDelta, 0f);
                Physics.SyncTransforms();

                Bounds fusBounds = MeasureActiveMeshBounds(plane);
                BoxCollider hullCol = wreck.AddComponent<BoxCollider>();
                hullCol.center = wreck.transform.InverseTransformPoint(fusBounds.center);
                hullCol.size = new Vector3(
                    Mathf.Clamp(fusBounds.size.x * 0.42f, 1.8f, 4.2f),
                    Mathf.Clamp(fusBounds.size.y * 0.72f, 1.4f, 3.0f),
                    Mathf.Clamp(fusBounds.size.z * 0.78f, 4.5f, 8.2f));
            }
            else
            {
                GameObject wing = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wing.name = "BrokenPlaneWing";
                wing.transform.SetParent(wreck.transform, false);
                wing.transform.localScale = new Vector3(4.8f, 0.25f, 1.6f);
            }

            // Environmental Storytelling: scorched sand trench, skid furrows, broken wing section, suitcases, emergency seats & sparks
            BuildCrashSiteStorytelling(wreck.transform, wreckXZ, baseYaw);

            // Soft radial smoke plume + fiery cowling flames (using ProceduralVfxFactory soft circle sprite)
            GameObject smokeObj = new GameObject("WreckSmokePlume");
            smokeObj.transform.SetParent(wreck.transform, false);
            smokeObj.transform.localPosition = new Vector3(0f, 0.65f, 1.55f);
            ParticleSystem ps = smokeObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 2.8f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.95f);
            main.gravityModifier = -0.22f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.22f, 0.20f, 0.19f, 0.56f), new Color(0.36f, 0.34f, 0.32f, 0.36f));
            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            Gradient sGrad = new Gradient();
            sGrad.SetKeys(
                new[] { new GradientColorKey(new Color(0.26f, 0.24f, 0.22f), 0f), new GradientColorKey(new Color(0.38f, 0.36f, 0.34f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.2f), new GradientAlphaKey(0f, 1f) });
            colLife.color = new ParticleSystem.MinMaxGradient(sGrad);
            var em = ps.emission;
            em.rateOverTime = 7f;
            ParticleSystemRenderer pr = smokeObj.GetComponent<ParticleSystemRenderer>();
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            pr.sharedMaterial = ProceduralVfxFactory.GetSoftParticleMaterial();
            ps.Play();

            GameObject fireObj = new GameObject("WreckCowlingFire");
            fireObj.transform.SetParent(wreck.transform, false);
            fireObj.transform.localPosition = new Vector3(0f, 0.50f, 1.65f);
            ParticleSystem fps = fireObj.AddComponent<ParticleSystem>();
            fps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var fMain = fps.main;
            fMain.playOnAwake = false;
            fMain.loop = true;
            fMain.startLifetime = 0.78f;
            fMain.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.9f);
            fMain.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.98f);
            fMain.gravityModifier = -0.35f;
            fMain.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.18f, 0.9f), new Color(1f, 0.32f, 0.06f, 0.85f));
            var fEm = fps.emission;
            fEm.rateOverTime = 12f;
            ParticleSystemRenderer fpr = fireObj.GetComponent<ParticleSystemRenderer>();
            fpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fpr.receiveShadows = false;
            fpr.sharedMaterial = ProceduralVfxFactory.GetAdditiveGlowMaterial();
            fps.Play();

            GameObject wreckGlow = new GameObject("WreckEmberLight");
            wreckGlow.transform.SetParent(wreck.transform, false);
            wreckGlow.transform.localPosition = new Vector3(0f, 1.15f, 1.45f);
            Light wl = wreckGlow.AddComponent<Light>();
            wl.type = LightType.Point;
            wl.color = new Color(1f, 0.46f, 0.14f);
            wl.range = 11f;
            wl.intensity = 2.6f;
            wl.shadows = LightShadows.None;
            wreck.AddComponent<CrashSiteAmbientFeedback>().Configure(wl);
        }

        private static float ComputeLowestActiveMeshVertexY(GameObject root)
        {
            float minY = float.MaxValue;
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(false);
            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter mf = filters[i];
                if (mf == null || mf.sharedMesh == null || !mf.gameObject.activeInHierarchy) continue;
                string n = mf.gameObject.name;
                if (n.IndexOf("Propeller", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Guard", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (!mf.sharedMesh.isReadable) continue;
                Vector3[] verts = mf.sharedMesh.vertices;
                Matrix4x4 l2w = mf.transform.localToWorldMatrix;
                for (int v = 0; v < verts.Length; v += 4)
                {
                    float wy = l2w.MultiplyPoint3x4(verts[v]).y;
                    if (wy < minY) minY = wy;
                }
            }
            return minY < float.MaxValue ? minY : MeasureActiveMeshBounds(root).min.y;
        }

        private static Bounds MeasureActiveMeshBounds(GameObject root)
        {
            Renderer[] rs = root.GetComponentsInChildren<Renderer>(false);
            bool hasBounds = false;
            Bounds combined = new Bounds(root.transform.position, Vector3.one);
            for (int i = 0; i < rs.Length; i++)
            {
                Renderer r = rs[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                string n = r.gameObject.name;
                if (n.IndexOf("Propeller", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Guard", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (!hasBounds)
                {
                    combined = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(r.bounds);
                }
            }
            return combined;
        }

        private static void BuildCrashSiteStorytelling(Transform wreckParent, Vector3 wreckXZ, Quaternion heading)
        {
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material scorchedSand = new Material(urp) { color = new Color(0.24f, 0.20f, 0.16f) };
            scorchedSand.SetFloat("_Smoothness", 0.08f);
            Material tornMetal = new Material(urp) { color = new Color(0.56f, 0.59f, 0.57f) };
            tornMetal.SetFloat("_Metallic", 0.72f); tornMetal.SetFloat("_Smoothness", 0.44f);
            Material seatCloth = new Material(urp) { color = new Color(0.18f, 0.22f, 0.27f) };
            Material luggageBrown = new Material(urp) { color = new Color(0.44f, 0.26f, 0.14f) };
            Material luggageRed = new Material(urp) { color = new Color(0.58f, 0.16f, 0.14f) };
            Material glassMat = new Material(urp) { color = new Color(0.55f, 0.78f, 0.88f) };
            glassMat.SetFloat("_Metallic", 0.25f); glassMat.SetFloat("_Smoothness", 0.92f);

            GameObject storyRoot = new GameObject("CrashSiteStoryProps");
            storyRoot.transform.SetParent(wreckParent, false);
            // Put story props directly in world coordinates grounded accurately on terrain
            storyRoot.transform.SetParent(wreckParent.parent, true);
            storyRoot.transform.position = Vector3.zero;
            storyRoot.transform.rotation = Quaternion.identity;
            storyRoot.transform.SetParent(wreckParent, true);

            // 1. Long twin scorched skid marks & displaced sand berms behind fuselage
            Vector3 backDir = -(heading * Vector3.forward);
            Vector3 rightDir = heading * Vector3.right;
            for (int seg = 0; seg < 6; seg++)
            {
                float d = 1.8f + seg * 1.95f;
                Vector3 skidCenter = wreckXZ + backDir * d;
                float gy = SampleGroundY(skidCenter);
                PlaceProp(storyRoot.transform, $"CrashSkidMark_{seg}", PrimitiveType.Cube,
                    new Vector3(skidCenter.x, gy - 0.04f, skidCenter.z),
                    heading * Quaternion.Euler(0f, Random.Range(-4f, 4f), 0f),
                    new Vector3(3.1f, 0.14f, 2.2f), scorchedSand, addCollider: false);
            }

            // Disturbed sand mound around buried nose
            Vector3 noseSoilPos = wreckXZ - backDir * 3.1f;
            float noseY = SampleGroundY(noseSoilPos);
            PlaceProp(storyRoot.transform, "ImpactSandBerm_Nose", PrimitiveType.Sphere,
                new Vector3(noseSoilPos.x, noseY - 0.15f, noseSoilPos.z), heading,
                new Vector3(4.2f, 1.05f, 2.6f), scorchedSand, addCollider: false);

            // 2. Broken wing section & twisted engine cowling plate
            Vector3 wingScrapPos = wreckXZ + rightDir * 4.4f - backDir * 1.4f;
            PlaceProp(storyRoot.transform, "SeveredWingTip", PrimitiveType.Cube,
                new Vector3(wingScrapPos.x, SampleGroundY(wingScrapPos) + 0.05f, wingScrapPos.z),
                Quaternion.Euler(14f, 72f, -22f), new Vector3(2.8f, 0.14f, 1.15f), tornMetal, addCollider: true);

            Vector3 panelPos = wreckXZ - rightDir * 3.9f + backDir * 2.2f;
            PlaceProp(storyRoot.transform, "CrackedControlPanel", PrimitiveType.Cube,
                new Vector3(panelPos.x, SampleGroundY(panelPos) + 0.14f, panelPos.z),
                Quaternion.Euler(26f, -35f, 18f), new Vector3(0.95f, 0.32f, 0.72f), tornMetal, addCollider: false);

            // 3. Broken cockpit glass shards, damaged aircraft seat & scattered luggage
            Vector3 glassPos = wreckXZ + rightDir * 2.1f + backDir * 0.5f;
            for (int g = 0; g < 3; g++)
            {
                Vector3 gp = glassPos + new Vector3(Random.Range(-0.9f, 0.9f), 0f, Random.Range(-0.9f, 0.9f));
                PlaceProp(storyRoot.transform, $"CanopyGlassShard_{g}", PrimitiveType.Cube,
                    new Vector3(gp.x, SampleGroundY(gp) + 0.04f, gp.z),
                    Quaternion.Euler(8f, g * 44f, 12f), new Vector3(0.45f, 0.04f, 0.35f), glassMat, addCollider: false);
            }

            Vector3 seatPos = wreckXZ - rightDir * 2.9f + backDir * 3.6f;
            float sy = SampleGroundY(seatPos);
            PlaceProp(storyRoot.transform, "EjectedPassengerSeat", PrimitiveType.Cube,
                new Vector3(seatPos.x, sy + 0.22f, seatPos.z), Quaternion.Euler(65f, 118f, 14f),
                new Vector3(0.68f, 0.86f, 0.52f), seatCloth, addCollider: true);

            Vector3 bag1 = wreckXZ + rightDir * 3.5f + backDir * 3.2f;
            PlaceProp(storyRoot.transform, "PassengerSuitcase_Leather", PrimitiveType.Cube,
                new Vector3(bag1.x, SampleGroundY(bag1) + 0.16f, bag1.z), Quaternion.Euler(8f, 34f, -6f),
                new Vector3(0.68f, 0.32f, 0.46f), luggageBrown, addCollider: true);

            Vector3 bag2 = wreckXZ - rightDir * 2.1f + backDir * 5.2f;
            PlaceProp(storyRoot.transform, "EmergencyGearCase_Red", PrimitiveType.Cube,
                new Vector3(bag2.x, SampleGroundY(bag2) + 0.15f, bag2.z), Quaternion.Euler(-5f, 142f, 9f),
                new Vector3(0.58f, 0.28f, 0.42f), luggageRed, addCollider: true);

            // 4. Interactive Flight Recorder / Black Box right beside the cockpit tail
            Vector3 bbXZ = wreckXZ + rightDir * 2.65f + backDir * 1.75f;
            float bby = SampleGroundY(bbXZ);
            GameObject bb = new GameObject("FlightRecorderBlackBox");
            bb.transform.SetParent(storyRoot.transform, false);
            bb.transform.position = new Vector3(bbXZ.x, bby + 0.20f, bbXZ.z);
            bb.transform.rotation = Quaternion.Euler(0f, 32f, 0f);

            Material orangeMat = new Material(urp) { color = new Color(0.95f, 0.36f, 0.08f) };
            orangeMat.SetFloat("_Metallic", 0.35f); orangeMat.SetFloat("_Smoothness", 0.55f);
            PlaceProp(bb.transform, "BlackBoxCase", PrimitiveType.Cube, Vector3.zero, Quaternion.identity, new Vector3(0.46f, 0.30f, 0.34f), orangeMat, addCollider: false);
            Material strobeMat = new Material(urp) { color = new Color(1f, 0.24f, 0.14f) };
            if (strobeMat.HasProperty("_EmissionColor")) { strobeMat.EnableKeyword("_EMISSION"); strobeMat.SetColor("_EmissionColor", new Color(1f, 0.2f, 0.1f) * 3.0f); }
            PlaceProp(bb.transform, "BlackBoxBeacon", PrimitiveType.Sphere, new Vector3(0f, 0.19f, 0.08f), Quaternion.identity, Vector3.one * 0.10f, strobeMat, addCollider: false);

            Light bbl = bb.AddComponent<Light>();
            bbl.type = LightType.Point; bbl.color = new Color(1f, 0.28f, 0.12f); bbl.range = 4.2f; bbl.intensity = 1.6f; bbl.shadows = LightShadows.None;
            BoxCollider bbCol = bb.AddComponent<BoxCollider>();
            bbCol.size = new Vector3(0.65f, 0.55f, 0.65f);
            bb.AddComponent<FlightRecorderInteractable>().ConfigureBeacon(bbl);
        }

        private static GameObject PlaceProp(Transform parent, string name, PrimitiveType pt, Vector3 worldPos, Quaternion worldRot, Vector3 scale, Material mat, bool addCollider)
        {
            GameObject go = GameObject.CreatePrimitive(pt);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = worldRot;
            go.transform.localScale = scale;
            if (!addCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Destroy(c);
            }
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static Vector3 SampleGroundNormal(Vector3 worldPos)
        {
            Terrain t = Terrain.activeTerrain;
            if (t == null || t.terrainData == null) return Vector3.up;
            Vector3 local = worldPos - t.transform.position;
            float nx = Mathf.Clamp01(local.x / Mathf.Max(0.01f, t.terrainData.size.x));
            float nz = Mathf.Clamp01(local.z / Mathf.Max(0.01f, t.terrainData.size.z));
            return t.terrainData.GetInterpolatedNormal(nx, nz);
        }

        private static void ClearStrayFoliageAroundCrashSite(Vector3 centerXZ, float radius)
        {
            GameObject decor = GameObject.Find("EnvironmentDecor");
            if (decor == null) return;
            for (int i = decor.transform.childCount - 1; i >= 0; i--)
            {
                Transform c = decor.transform.GetChild(i);
                if (c == null) continue;
                string n = c.name;
                if (!(n.Contains("Palm") || n.Contains("Tree") || n.Contains("Fern") || n.Contains("Grass") || n.Contains("Rock"))) continue;
                Vector2 d = new Vector2(c.position.x - centerXZ.x, c.position.z - centerXZ.z);
                if (d.magnitude <= radius)
                {
                    c.gameObject.SetActive(false);
                }
            }
        }

        private static float SampleGroundY(Vector3 worldPos)
        {
            Terrain t = Terrain.activeTerrain;
            if (t != null) return t.SampleHeight(worldPos) + t.transform.position.y;
            return 1.2f;
        }

        private void CleanupCinematicObjects()
        {
            if (planeRoot != null) Destroy(planeRoot);
        }

        private static void DisableLandingGearParts(Transform root)
        {
            if (root == null) return;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i);
                string n = c.name;
                if (n.IndexOf("Wheel", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Tire", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Gear", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Guard", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Drop", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Tank", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Bomb", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    c.gameObject.SetActive(false);
                }
                else
                {
                    DisableLandingGearParts(c);
                }
            }
        }

        private static Transform FindChildByName(Transform root, string target)
        {
            if (root == null) return null;
            if (root.name.Equals(target, System.StringComparison.OrdinalIgnoreCase)) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildByName(root.GetChild(i), target);
                if (found != null) return found;
            }
            return null;
        }

        private static void StripZeroThirdPartyComponents(GameObject go)
        {
            Component[] comps = go.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < comps.Length; i++)
            {
                Component c = comps[i];
                if (c == null) continue;
                if (c.GetType().Name == "ZeroController" || c is Animator || c is Collider)
                {
                    if (Application.isPlaying) Destroy(c);
                    else DestroyImmediate(c);
                }
            }
        }

        private static void EnsureUrpMaterialsRuntime(GameObject go)
        {
            Shader urp = Shader.Find("Universal Render Pipeline/Lit");
            if (urp == null) return;
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null) continue;
                Material[] mats = rs[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] != null && mats[m].shader != urp && mats[m].shader != null && mats[m].shader.name == "Standard")
                    {
                        mats[m].shader = urp;
                    }
                }
            }
        }
    }

    public class CrashSiteAmbientFeedback : MonoBehaviour
    {
        private Light emberLight;
        private float nextSparkTime;

        public void Configure(Light lightRef) => emberLight = lightRef;

        private void Update()
        {
            if (emberLight != null)
            {
                emberLight.intensity = 2.1f + Mathf.PerlinNoise(Time.time * 7.5f, 2.3f) * 1.4f;
            }
            if (Time.time >= nextSparkTime)
            {
                nextSparkTime = Time.time + Random.Range(2.4f, 4.8f);
                ProceduralVfxFactory.SpawnElectricArcBurst(transform.position + Vector3.up * 0.45f);
            }
        }
    }

    public class FlightRecorderInteractable : MonoBehaviour, IInteractable
    {
        private Light beaconLight;
        private bool recovered;

        public void ConfigureBeacon(Light l) => beaconLight = l;

        public string InteractionPrompt => recovered
            ? "Replay Flight Recorder Black Box [E]"
            : "Inspect Flight Recorder (Black Box) [E]";

        private void Update()
        {
            if (beaconLight != null)
            {
                beaconLight.intensity = recovered ? 0.55f : (Mathf.PingPong(Time.time * 3.5f, 1f) * 2.2f);
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => interactor != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (interactor == null) return;
            ProceduralSfx.PlayAtPoint("radio_beep", transform.position, 0.72f);
            ProceduralVfxFactory.SpawnPickupSparkle(transform.position + Vector3.up * 0.3f, new Color(1f, 0.48f, 0.16f, 0.95f));
            if (!recovered)
            {
                recovered = true;
                interactor.Inventory?.AddItemAmount(ItemId.ScrapMetal, 2);
                interactor.Inventory?.AddItemAmount(ItemId.CableConnector, 1);
                interactor.Inventory?.AddItemAmount(ItemId.Medkit, 1);
                CampaignStoryManager.Instance?.NotifyLoreDiscovered("Black Box: Magnetic Anomaly",
                    "BLACK BOX LOG: \"Instrument blackout at Sector 9! Massive subterranean mineral pulse interfering with avionics—\" (+2 Scrap Metal, +1 Cable Connector, +1 Medkit)");
            }
            else
            {
                FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                    "BLACK BOX: \"Instrument blackout! Subterranean mineral pulse beneath the Archipelago—\"", 4.5f);
            }
        }
    }
}
