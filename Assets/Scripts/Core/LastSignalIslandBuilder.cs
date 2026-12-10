using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Builds a clean offline HUD and provides a runtime fallback island builder if an empty scene is played.
    /// </summary>
    public static class LastSignalIslandBuilder
    {
        public static void BuildPlayableIsland(bool runtime)
        {
            GameObject root = new GameObject("LAST_SIGNAL_ISLAND");

            if (Object.FindAnyObjectByType<Light>() == null)
            {
                GameObject lightGo = new GameObject("Directional Light");
                Light light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(1f, 0.93f, 0.78f);
                light.intensity = 1.35f;
                light.shadows = LightShadows.Soft;
                lightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
                lightGo.transform.SetParent(root.transform);
            }

            GameObject managers = new GameObject("GameManagers");
            managers.transform.SetParent(root.transform);
            GameStateManager gsm = managers.AddComponent<GameStateManager>();
            ObjectiveTracker objectives = managers.AddComponent<ObjectiveTracker>();

            GameObject env = new GameObject("Environment");
            env.transform.SetParent(root.transform);

            GameObject ocean = CreatePrimitive(env.transform, "Ocean_Visual", PrimitiveType.Plane,
                new Vector3(0f, -0.35f, 0f), new Vector3(90f, 1f, 90f), new Color(0.05f, 0.35f, 0.55f, 0.8f));
            DestroyCompat(ocean.GetComponent<Collider>());

            CreatePrimitive(env.transform, "Beach_Start", PrimitiveType.Cube,
                new Vector3(-18f, 0f, 0f), new Vector3(34f, 1.1f, 36f), new Color(0.76f, 0.7f, 0.45f));
            CreatePrimitive(env.transform, "Island_Camp", PrimitiveType.Cube,
                new Vector3(18f, 0f, 0f), new Vector3(36f, 1.1f, 36f), new Color(0.28f, 0.55f, 0.28f));

            GameObject water = CreatePrimitive(env.transform, "DeepWater_Hazard", PrimitiveType.Cube,
                new Vector3(0f, -0.7f, 0f), new Vector3(14f, 1f, 40f), new Color(0.08f, 0.28f, 0.5f, 0.7f));
            water.GetComponent<Collider>().isTrigger = true;
            HazardZone hazard = water.AddComponent<HazardZone>();

            GameObject bridge = CreatePrimitive(env.transform, "Official_Bridge", PrimitiveType.Cube,
                new Vector3(0f, 0.65f, 0f), new Vector3(16f, 0.35f, 3.4f), new Color(0.45f, 0.32f, 0.18f));
            bridge.AddComponent<OfficialAssetTag>()
                .Configure(OfficialAssetTag.OfficialAssetType.Bridge, "Connects beach to radio camp over hazard water.");

            GameObject player = CreatePlayer(root.transform, new Vector3(-22f, 1.6f, 0f), Quaternion.Euler(0f, 80f, 0f));
            Transform respawn = new GameObject("RespawnPoint").transform;
            respawn.SetParent(root.transform);
            respawn.position = new Vector3(-22f, 1.6f, 0f);
            hazard.SetRespawnPoint(respawn);

            InventorySystem inventory = player.GetComponent<InventorySystem>();
            PlayerInteractor interactor = player.GetComponent<PlayerInteractor>();

            CreateCrate(env.transform, "Official_WoodenCrate_Fuse", new Vector3(-14f, 1.1f, 6f), ItemId.Fuse);
            CreateCrate(env.transform, "Official_WoodenCrate_PowerCell", new Vector3(-12f, 1.1f, -5f), ItemId.PowerCell);
            CreateCrate(env.transform, "Official_WoodenCrate_RadioModule", new Vector3(12f, 1.1f, 7f), ItemId.RadioModule);

            GameObject generatorGo = CreatePrimitive(env.transform, "Generator", PrimitiveType.Cube,
                new Vector3(9f, 1.15f, -7.5f), new Vector3(1.4f, 1.2f, 1.1f), new Color(0.32f, 0.34f, 0.36f));
            GameObject genLightGo = CreatePrimitive(generatorGo.transform, "GeneratorLight", PrimitiveType.Sphere,
                generatorGo.transform.position + new Vector3(0f, 0.85f, 0f), Vector3.one * 0.28f, new Color(1f, 0.3f, 0.15f));
            DestroyCompat(genLightGo.GetComponent<Collider>());
            Light genPointLight = genLightGo.AddComponent<Light>();
            genPointLight.type = LightType.Point;
            genPointLight.range = 6f;

            GameObject cableRoot = new GameObject("Official_PowerCable_Network");
            cableRoot.transform.SetParent(env.transform);
            cableRoot.AddComponent<OfficialAssetTag>()
                .Configure(OfficialAssetTag.OfficialAssetType.PowerCable, "Sequential cable nodes restore power from Generator to Military Radio.");

            Vector3[] nodePositions =
            {
                new Vector3(10.5f, 0.75f, -6f),
                new Vector3(13.5f, 0.75f, -3f),
                new Vector3(16.5f, 0.75f, -0.5f),
                new Vector3(19.5f, 0.75f, 1.5f)
            };

            for (int i = 0; i < nodePositions.Length; i++)
            {
                GameObject nodeGo = CreatePrimitive(cableRoot.transform, $"PowerCable_Node_{i + 1}", PrimitiveType.Cylinder,
                    nodePositions[i], new Vector3(0.55f, 0.2f, 0.55f), new Color(0.35f, 0.35f, 0.35f));
                nodeGo.AddComponent<PowerCableNode>();

                if (i < nodePositions.Length - 1)
                {
                    Vector3 a = nodePositions[i];
                    Vector3 b = nodePositions[i + 1];
                    Vector3 mid = (a + b) * 0.5f;
                    GameObject segment = CreatePrimitive(cableRoot.transform, $"CableSegment_{i}", PrimitiveType.Cube,
                        mid + Vector3.up * 0.08f, Vector3.one, new Color(0.15f, 0.15f, 0.17f));
                    DestroyCompat(segment.GetComponent<Collider>());
                    float length = Vector3.Distance(a, b);
                    segment.transform.localScale = new Vector3(0.14f, 0.12f, length);
                    segment.transform.LookAt(b + Vector3.up * 0.08f);
                }
            }

            PowerCableNetwork network = cableRoot.AddComponent<PowerCableNetwork>();
            GeneratorStation generator = generatorGo.AddComponent<GeneratorStation>();
            generator.Bind(network, genPointLight, genLightGo.GetComponent<Renderer>());
            network.BindGenerator(generator, System.Array.Empty<Renderer>());
            network.RebuildNodes();

            GameObject radioGo = CreatePrimitive(env.transform, "Official_MilitaryRadio", PrimitiveType.Cube,
                new Vector3(22f, 1.25f, 2f), new Vector3(1.2f, 1.4f, 0.8f), new Color(0.25f, 0.3f, 0.22f));
            MilitaryRadioStation radio = radioGo.AddComponent<MilitaryRadioStation>();
            radio.BindPowerNetwork(network);
            radioGo.AddComponent<OfficialAssetTag>()
                .Configure(OfficialAssetTag.OfficialAssetType.MilitaryRadio, "Final repair + rescue signal transmission.");

            BuildHUD(root.transform, objectives, interactor, inventory, radio, gsm, generator, network);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.55f, 0.6f);

            Debug.Log(runtime
                ? "[LAST SIGNAL] Runtime fallback island built."
                : "[LAST SIGNAL] Base island built.");
        }

        public static GameObject CreatePlayer(Transform parent, Vector3 position, Quaternion rotation)
        {
            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.transform.SetParent(parent);
            player.transform.position = position;
            player.transform.rotation = rotation;

            Renderer playerRenderer = player.GetComponent<Renderer>();
            if (playerRenderer != null)
            {
                playerRenderer.enabled = false;
            }

            CapsuleCollider capsule = player.GetComponent<CapsuleCollider>();
            if (capsule != null)
            {
                DestroyCompat(capsule);
            }

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.38f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 52f;
            cc.stepOffset = 0.45f;
            cc.skinWidth = 0.08f;
            cc.minMoveDistance = 0f;

            GameObject pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(player.transform);
            pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            pivot.transform.localRotation = Quaternion.identity;

            GameObject camGo = new GameObject("PlayerCamera");
            camGo.transform.SetParent(pivot.transform);
            camGo.transform.localPosition = Vector3.zero;
            camGo.transform.localRotation = Quaternion.identity;
            Camera cam = camGo.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 500f;
            camGo.AddComponent<AudioListener>();

            FirstPersonPlayerController controller = player.AddComponent<FirstPersonPlayerController>();
            SetField(controller, "characterController", cc);
            SetField(controller, "cameraPivot", pivot.transform);
            SetField(controller, "playerCamera", cam);

            player.AddComponent<InventorySystem>();
            player.AddComponent<PlayerHealth>();
            PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
            SetField(interactor, "rayOrigin", cam.transform);

            CreateSurvivalSword(camGo.transform, interactor);

            try { player.tag = "Player"; }
            catch { /* Tag may be missing; hazard also detects controller. */ }

            return player;
        }

        private static void CreateSurvivalSword(Transform cameraTransform, PlayerInteractor interactor)
        {
            GameObject pivot = new GameObject("SwordPivot");
            pivot.transform.SetParent(cameraTransform, false);
            pivot.transform.localPosition = new Vector3(0.36f, -0.32f, 0.56f);
            pivot.transform.localRotation = Quaternion.Euler(14f, -18f, 10f);

            GameObject model = SwordMeshFactory.BuildSwordVisualHierarchy(pivot.transform, "SurvivalSwordModel");

            SurvivalSwordController sword = pivot.AddComponent<SurvivalSwordController>();
            sword.Bind(pivot.transform, model, interactor, startEquipped: true);

            SwordViewmodelIK viewIk = pivot.AddComponent<SwordViewmodelIK>();
            Transform camPivot = cameraTransform.parent != null ? cameraTransform.parent : cameraTransform;
            viewIk.Bind(pivot.transform, camPivot);
        }

        private static void CreateCrate(Transform parent, string name, Vector3 position, ItemId item)
        {
            GameObject crate = CreatePrimitive(parent, name, PrimitiveType.Cube, position, new Vector3(1.1f, 1.1f, 1.1f),
                new Color(0.55f, 0.38f, 0.2f));
            WoodenCrateInteractable crateInteractable = crate.AddComponent<WoodenCrateInteractable>();
            crateInteractable.Configure(item, null, crate, directGrant: true);
            crate.AddComponent<OfficialAssetTag>()
                .Configure(OfficialAssetTag.OfficialAssetType.WoodenCrate, $"Contains {item} for island repair.");
        }

        public static void BuildHUD(
            Transform parent,
            ObjectiveTracker objectives,
            PlayerInteractor interactor,
            InventorySystem inventory,
            MilitaryRadioStation radio,
            GameStateManager gsm,
            GeneratorStation generator = null,
            PowerCableNetwork network = null)
        {
            GameObject canvasGo = new GameObject("HUD_Canvas");
            canvasGo.transform.SetParent(parent);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.transform.SetParent(parent);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            GameObject gameplayRoot = CreateUIPanel(canvasGo.transform, "GameplayHUD", Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0f), false);

            // Underwater blue screen tint & damage red flash (hidden unless active)
            GameObject waterTint = CreateUIPanel(gameplayRoot.transform, "UnderwaterTint", Vector2.zero, Vector2.one, new Color(0.04f, 0.32f, 0.52f, 0.38f), false);
            waterTint.SetActive(false);

            GameObject dmgFlashGo = CreateUIPanel(gameplayRoot.transform, "DamageFlash", Vector2.zero, Vector2.one, new Color(0.85f, 0.08f, 0.08f, 0f), false);
            Image dmgFlashImg = dmgFlashGo.GetComponent<Image>();
            dmgFlashImg.enabled = false;

            // Top-left Chapter & Objective Card
            GameObject objBg = CreateUIPanel(gameplayRoot.transform, "ObjectiveCard", new Vector2(0.02f, 0.85f), new Vector2(0.60f, 0.975f), new Color(0.05f, 0.08f, 0.12f, 0.76f), false);
            Text chapterText = CreateText(objBg.transform, "ChapterText", new Vector2(0f, 0.56f), new Vector2(1f, 0.98f), 15, TextAnchor.MiddleLeft, FontStyle.Bold);
            chapterText.color = new Color(0.45f, 0.94f, 0.68f);
            Text objectiveText = CreateText(objBg.transform, "ObjectiveText", new Vector2(0f, 0.02f), new Vector2(1f, 0.62f), 20, TextAnchor.MiddleLeft, FontStyle.Bold);

            // Center Crosshair Dot
            GameObject crosshair = CreateUIPanel(gameplayRoot.transform, "Crosshair", new Vector2(0.498f, 0.497f), new Vector2(0.502f, 0.503f), new Color(1f, 1f, 1f, 0.88f), false);
            crosshair.GetComponent<Image>().raycastTarget = false;

            // Interaction Prompt Pill
            GameObject promptBg = CreateUIPanel(gameplayRoot.transform, "PromptBackground", new Vector2(0.28f, 0.13f), new Vector2(0.72f, 0.20f), new Color(0.05f, 0.08f, 0.12f, 0.78f), false);
            Text promptText = CreateText(promptBg.transform, "PromptText", Vector2.zero, Vector2.one, 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            promptText.color = new Color(1f, 0.92f, 0.55f);

            // Separate toast/banner layer (does not overwrite chapter objective)
            GameObject toastBg = CreateUIPanel(gameplayRoot.transform, "ToastBackground", new Vector2(0.18f, 0.72f), new Vector2(0.82f, 0.80f), new Color(0.05f, 0.09f, 0.12f, 0.82f), false);
            Text toastText = CreateText(toastBg.transform, "ToastText", Vector2.zero, Vector2.one, 22, TextAnchor.MiddleCenter, FontStyle.Bold);
            toastText.color = new Color(1f, 0.93f, 0.62f);
            toastBg.SetActive(false);

            // Bottom-left Inventory & Status Card
            GameObject invBg = CreateUIPanel(gameplayRoot.transform, "InventoryCard", new Vector2(0.02f, 0.02f), new Vector2(0.66f, 0.105f), new Color(0.05f, 0.08f, 0.12f, 0.74f), false);
            Text inventoryText = CreateText(invBg.transform, "InventoryText", new Vector2(0f, 0.38f), new Vector2(1f, 1f), 17, TextAnchor.MiddleLeft, FontStyle.Bold);
            Text controlsHint = CreateText(invBg.transform, "ControlsHint", new Vector2(0f, 0f), new Vector2(1f, 0.42f), 14, TextAnchor.MiddleLeft, FontStyle.Normal);
            controlsHint.color = new Color(0.78f, 0.86f, 0.92f);

            // Top-right Health & Stamina Vitals
            GameObject vitalsBg = CreateUIPanel(gameplayRoot.transform, "VitalsCard", new Vector2(0.76f, 0.87f), new Vector2(0.98f, 0.97f), new Color(0.05f, 0.08f, 0.12f, 0.76f), false);
            Text healthLabel = CreateText(vitalsBg.transform, "HealthLabel", new Vector2(0.02f, 0.56f), new Vector2(0.98f, 0.96f), 17, TextAnchor.MiddleLeft, FontStyle.Bold);
            healthLabel.color = new Color(0.98f, 0.86f, 0.86f);
            healthLabel.text = "HP 100/100";

            GameObject hpBarGo = CreateUIPanel(vitalsBg.transform, "HealthBar", new Vector2(0.04f, 0.34f), new Vector2(0.96f, 0.56f), new Color(0.14f, 0.06f, 0.06f, 0.95f), false);
            Slider healthSlider = hpBarGo.AddComponent<Slider>();
            GameObject hpFillArea = CreateUIPanel(hpBarGo.transform, "Fill Area", new Vector2(0.01f, 0.12f), new Vector2(0.99f, 0.88f), Color.clear, false);
            GameObject hpFill = CreateUIPanel(hpFillArea.transform, "Fill", Vector2.zero, Vector2.one, new Color(0.86f, 0.22f, 0.22f, 1f), false);
            healthSlider.fillRect = hpFill.GetComponent<RectTransform>();
            healthSlider.minValue = 0f;
            healthSlider.maxValue = 1f;
            healthSlider.value = 1f;

            GameObject stamBarGo = CreateUIPanel(vitalsBg.transform, "StaminaBar", new Vector2(0.04f, 0.10f), new Vector2(0.96f, 0.24f), new Color(0.08f, 0.12f, 0.16f, 0.95f), false);
            Slider staminaSlider = stamBarGo.AddComponent<Slider>();
            GameObject stamFillArea = CreateUIPanel(stamBarGo.transform, "Fill Area", new Vector2(0.01f, 0.12f), new Vector2(0.99f, 0.88f), Color.clear, false);
            GameObject stamFill = CreateUIPanel(stamFillArea.transform, "Fill", Vector2.zero, Vector2.one, new Color(0.96f, 0.78f, 0.24f, 1f), false);
            staminaSlider.fillRect = stamFill.GetComponent<RectTransform>();
            staminaSlider.minValue = 0f;
            staminaSlider.maxValue = 1f;
            staminaSlider.value = 1f;

            // Signal Progress Bar
            GameObject signalRoot = CreateUIPanel(gameplayRoot.transform, "SignalBar", new Vector2(0.25f, 0.24f), new Vector2(0.75f, 0.29f), new Color(0.04f, 0.06f, 0.1f, 0.82f), false);
            Slider slider = signalRoot.AddComponent<Slider>();
            CreateUIPanel(signalRoot.transform, "Background", Vector2.zero, Vector2.one, new Color(0.1f, 0.12f, 0.15f, 0.9f), false);
            GameObject fillArea = CreateUIPanel(signalRoot.transform, "Fill Area", new Vector2(0.015f, 0.16f), new Vector2(0.985f, 0.84f), new Color(0f, 0f, 0f, 0f), false);
            GameObject fill = CreateUIPanel(fillArea.transform, "Fill", Vector2.zero, Vector2.one, new Color(0.18f, 0.88f, 0.48f, 1f), false);
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;
            signalRoot.SetActive(false);

            Text signalLabel = CreateText(gameplayRoot.transform, "SignalLabel", new Vector2(0.25f, 0.295f), new Vector2(0.75f, 0.35f), 20, TextAnchor.MiddleCenter, FontStyle.Bold);
            signalLabel.color = new Color(0.5f, 1f, 0.72f);

            // Oxygen / Drowning Progress Bar
            GameObject oxRoot = CreateUIPanel(gameplayRoot.transform, "OxygenBar", new Vector2(0.32f, 0.79f), new Vector2(0.68f, 0.83f), new Color(0.03f, 0.08f, 0.14f, 0.82f), false);
            Slider oxSlider = oxRoot.AddComponent<Slider>();
            CreateUIPanel(oxRoot.transform, "Background", Vector2.zero, Vector2.one, new Color(0.08f, 0.14f, 0.22f, 0.9f), false);
            GameObject oxFillArea = CreateUIPanel(oxRoot.transform, "Fill Area", new Vector2(0.015f, 0.18f), new Vector2(0.985f, 0.82f), new Color(0f, 0f, 0f, 0f), false);
            GameObject oxFill = CreateUIPanel(oxFillArea.transform, "Fill", Vector2.zero, Vector2.one, new Color(0.22f, 0.78f, 1f, 1f), false);
            oxSlider.fillRect = oxFill.GetComponent<RectTransform>();
            oxSlider.minValue = 0f;
            oxSlider.maxValue = 1f;
            oxSlider.value = 1f;
            oxRoot.SetActive(false);

            Text oxLabel = CreateText(gameplayRoot.transform, "OxygenLabel", new Vector2(0.25f, 0.835f), new Vector2(0.75f, 0.88f), 19, TextAnchor.MiddleCenter, FontStyle.Bold);
            oxLabel.color = new Color(0.55f, 0.90f, 1f);
            oxLabel.gameObject.SetActive(false);

            // Pause Panel
            GameObject pausePanel = CreatePausePanel(canvasGo.transform);
            pausePanel.SetActive(false);
            Button pauseResumeBtn = pausePanel.transform.Find("ResumeButton").GetComponent<Button>();
            Button pauseRestartBtn = pausePanel.transform.Find("RestartButton").GetComponent<Button>();

            // Victory & GameOver Panels
            GameObject victory = CreateEndPanel(canvasGo.transform, "VictoryPanel", "LAST SIGNAL SENT",
                "Your rescue transmission reached the outside world. Coast Guard extraction is inbound!", "Replay", new Color(0.12f, 0.58f, 0.32f, 1f));
            Text victoryStats = CreateText(victory.transform, "StatsText", new Vector2(0.14f, 0.13f), new Vector2(0.86f, 0.27f), 19, TextAnchor.MiddleCenter, FontStyle.Bold);
            victoryStats.color = new Color(0.76f, 0.94f, 0.84f);

            GameObject gameOver = CreateEndPanel(canvasGo.transform, "GameOverPanel", "SIGNAL LOST",
                "You were overwhelmed by the island's hazards.", "Retry", new Color(0.68f, 0.22f, 0.18f, 1f));
            victory.SetActive(false);
            gameOver.SetActive(false);

            Button victoryBtn = victory.transform.Find("Button").GetComponent<Button>();
            Button gameOverBtn = gameOver.transform.Find("Button").GetComponent<Button>();

            GameHUD hud = canvasGo.AddComponent<GameHUD>();
            SetField(hud, "chapterText", chapterText);
            SetField(hud, "objectiveText", objectiveText);
            SetField(hud, "toastText", toastText);
            SetField(hud, "promptText", promptText);
            SetField(hud, "inventoryText", inventoryText);
            SetField(hud, "signalSlider", slider);
            SetField(hud, "signalLabel", signalLabel);
            SetField(hud, "healthSlider", healthSlider);
            SetField(hud, "healthLabel", healthLabel);
            SetField(hud, "staminaSlider", staminaSlider);
            SetField(hud, "damageFlashImage", dmgFlashImg);
            SetField(hud, "gameplayHudRoot", gameplayRoot);
            SetField(hud, "victoryPanel", victory);
            SetField(hud, "victoryStatsText", victoryStats);
            SetField(hud, "gameOverPanel", gameOver);
            SetField(hud, "victoryReplayButton", victoryBtn);
            SetField(hud, "gameOverRetryButton", gameOverBtn);
            hud.BindRuntime(objectives, interactor, inventory, radio, gsm, generator, network, pausePanel, pauseResumeBtn, pauseRestartBtn, controlsHint, oxSlider, oxLabel, waterTint);
            MiniGameOverlayController.EnsureOnCanvas(canvasGo.transform)?.ForceClose(silent: true);
        }

        private static GameObject CreatePausePanel(Transform parent)
        {
            GameObject panel = CreateUIPanel(parent, "PausePanel", Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.76f), true);
            CreateText(panel.transform, "Title", new Vector2(0.25f, 0.65f), new Vector2(0.75f, 0.78f), 46, TextAnchor.MiddleCenter, FontStyle.Bold).text = "GAME PAUSED";
            CreateText(panel.transform, "Body", new Vector2(0.2f, 0.54f), new Vector2(0.8f, 0.64f), 22, TextAnchor.MiddleCenter, FontStyle.Normal).text =
                "Press [P] or [Esc] to resume. [G] recalls a thrown sword.";

            GameObject resumeGo = CreateUIPanel(panel.transform, "ResumeButton", new Vector2(0.38f, 0.40f), new Vector2(0.62f, 0.49f), new Color(0.15f, 0.55f, 0.35f, 1f), true);
            Button resumeBtn = resumeGo.AddComponent<Button>();
            resumeBtn.targetGraphic = resumeGo.GetComponent<Image>();
            CreateText(resumeGo.transform, "Label", Vector2.zero, Vector2.one, 24, TextAnchor.MiddleCenter, FontStyle.Bold).text = "Resume";

            GameObject restartGo = CreateUIPanel(panel.transform, "RestartButton", new Vector2(0.38f, 0.28f), new Vector2(0.62f, 0.37f), new Color(0.28f, 0.36f, 0.46f, 1f), true);
            Button restartBtn = restartGo.AddComponent<Button>();
            restartBtn.targetGraphic = restartGo.GetComponent<Image>();
            CreateText(restartGo.transform, "Label", Vector2.zero, Vector2.one, 22, TextAnchor.MiddleCenter, FontStyle.Bold).text = "Restart Checkpoint";

            return panel;
        }

        private static GameObject CreateEndPanel(Transform parent, string name, string title, string body, string buttonLabel, Color buttonColor)
        {
            GameObject panel = CreateUIPanel(parent, name, Vector2.zero, Vector2.one, new Color(0.02f, 0.04f, 0.07f, 0.84f), true);
            CreateText(panel.transform, "Title", new Vector2(0.18f, 0.62f), new Vector2(0.82f, 0.78f), 48, TextAnchor.MiddleCenter, FontStyle.Bold).text = title;
            CreateText(panel.transform, "Body", new Vector2(0.2f, 0.47f), new Vector2(0.8f, 0.61f), 24, TextAnchor.MiddleCenter, FontStyle.Normal).text = body;

            GameObject buttonGo = CreateUIPanel(panel.transform, "Button", new Vector2(0.38f, 0.31f), new Vector2(0.62f, 0.41f), buttonColor, true);
            Button button = buttonGo.AddComponent<Button>();
            button.targetGraphic = buttonGo.GetComponent<Image>();
            CreateText(buttonGo.transform, "Label", Vector2.zero, Vector2.one, 24, TextAnchor.MiddleCenter, FontStyle.Bold).text = buttonLabel;
            return panel;
        }

        private static GameObject CreateUIPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color, bool raycastTarget = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycastTarget;
            return go;
        }

        private static Text CreateText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, int fontSize, TextAnchor align, FontStyle style)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = new Vector2(12f, 4f);
            rt.offsetMax = new Vector2(-12f, -4f);
            Text text = go.AddComponent<Text>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Segoe UI", "Helvetica" }, fontSize);

            text.font = font;
            text.fontSize = fontSize;
            text.alignment = align;
            text.fontStyle = style;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = string.Empty;
            return text;
        }

        private static GameObject CreatePrimitive(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = position;
            go.transform.localScale = scale;

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material mat = new Material(shader);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                renderer.sharedMaterial = mat;
            }

            return go;
        }

        private static void DestroyCompat(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            if (target == null) return;
            var field = target.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field?.SetValue(target, value);
        }
    }
}
