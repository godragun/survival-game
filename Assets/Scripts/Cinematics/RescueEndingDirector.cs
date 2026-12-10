using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Gamora.LastSignal
{
    /// <summary>
    /// Chapter 6 Rescue Ending Cinematic powered by RTS: Helicopter Low Poly (Raptor3D MSH_N2):
    /// Illuminates the radio tower & skyward signal beam with rising energy particles,
    /// flies the animated Rescue Helicopter in over the ocean with spinning rotors, nav strobes & rotor downwash VFX,
    /// plays final radio transmission & Coast Guard confirmation dialogue,
    /// displays "LAST SIGNAL — RESCUE CONFIRMED", and transitions cleanly to Victory summary.
    /// </summary>
    public class RescueEndingDirector : MonoBehaviour
    {
        public static RescueEndingDirector Instance { get; private set; }

        [SerializeField] private GameObject helicopterPrefab;

        private GameObject cinemaUiRoot;
        private Image fadeOverlay;
        private Text dialogueText;
        private Text bannerText;
        private GameObject chopperRoot;
        private readonly List<Transform> mainRotors = new List<Transform>();
        private readonly List<Transform> tailRotors = new List<Transform>();
        private GameObject beamRoot;
        private AudioSource rotorAudio;
        private bool playing;

        public void SetHelicopterPrefab(GameObject prefab)
        {
            if (prefab != null) helicopterPrefab = prefab;
        }

        public static RescueEndingDirector EnsureInScene()
        {
            if (Instance != null) return Instance;
            RescueEndingDirector existing = FindAnyObjectByType<RescueEndingDirector>();
            if (existing != null) { Instance = existing; return existing; }

            GameObject go = new GameObject("RescueEndingDirector");
            return go.AddComponent<RescueEndingDirector>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void PlayEndingSequence(Vector3 radioPos, Action onCompleted)
        {
            if (playing) return;
            StartCoroutine(EndingRoutine(radioPos, onCompleted));
        }

        private IEnumerator EndingRoutine(Vector3 radioPos, Action onCompleted)
        {
            playing = true;
            GameStateManager.Instance?.EnterCinematic();

            Camera cam = Camera.main;
            Transform origParent = cam != null ? cam.transform.parent : null;
            Vector3 origLp = cam != null ? cam.transform.localPosition : Vector3.zero;
            Quaternion origLr = cam != null ? cam.transform.localRotation : Quaternion.identity;

            Behaviour brainComp = null;
            if (cam != null)
            {
                cam.gameObject.SetActive(true);
                cam.enabled = true;
                brainComp = cam.GetComponent("CinemachineBrain") as Behaviour;
                if (brainComp != null) brainComp.enabled = false;
                cam.transform.SetParent(null, true);
            }

            BuildEndingUi();
            BuildSignalBeam(radioPos);
            BuildRescueChopper();
            PlayChopperRotorAudio();

            Vector3 chopperStart = radioPos + new Vector3(110f, 40f, 75f);
            Vector3 chopperHover = radioPos + new Vector3(11f, 15.5f, 6f);
            chopperRoot.transform.position = chopperStart;
            chopperRoot.transform.LookAt(new Vector3(radioPos.x, chopperStart.y, radioPos.z));

            // Surge Lighthouse Beacon & Beam during Final Rescue Transmission
            LighthouseBeaconRotor lh = FindAnyObjectByType<LighthouseBeaconRotor>();
            lh?.SetSignalSurge(true);

            // Phase 1: Radio beam rises & spirals energy particles into the island sky
            SetDialogue("SURVIVOR: \"This is a survivor from the island. Can anybody hear me? The signal is active. Please respond.\"");
            float t = 0f;
            float signalTick = 0f;
            while (t < 3.6f)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                t += dt;
                float u = t / 3.6f;
                if (cam != null)
                {
                    cam.transform.position = Vector3.Lerp(radioPos + new Vector3(-9f, 5f, -10f), radioPos + new Vector3(-24f, 28f, -26f), u);
                    cam.transform.LookAt(radioPos + Vector3.up * 6f);
                }
                signalTick -= dt;
                if (signalTick <= 0f)
                {
                    signalTick = 0.25f;
                    ProceduralVfxFactory.SpawnFinalSignalSpiral(radioPos + Vector3.up * 2.2f);
                }
                SpinRotors(dt);
                yield return null;
            }

            // Phase 2: RTS Low Poly Helicopter banks in across ocean + rotor downwash VFX
            ProceduralSfx.PlayAtPoint("radio_beep", radioPos, 0.85f);
            SetDialogue("COAST GUARD RESCUE: \"We hear you. Rescue team is on the way. Hold your position.\"");
            t = 0f;
            float washTick = 0f;
            while (t < 4.8f)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                t += dt;
                float u = Mathf.SmoothStep(0f, 1f, t / 4.8f);
                chopperRoot.transform.position = Vector3.Lerp(chopperStart, chopperHover, u);
                Vector3 lookAtTarget = new Vector3(radioPos.x, chopperRoot.transform.position.y - Mathf.Lerp(1f, 3.2f, u), radioPos.z);
                chopperRoot.transform.LookAt(lookAtTarget);
                chopperRoot.transform.Rotate(Mathf.Lerp(9f, 0f, u), 0f, Mathf.Sin(t * 1.4f) * 3.5f, Space.Self);

                if (cam != null)
                {
                    cam.transform.position = Vector3.Lerp(radioPos + new Vector3(-24f, 28f, -26f), chopperHover + new Vector3(-16f, 4.5f, -15f), u);
                    cam.transform.LookAt(Vector3.Lerp(radioPos + Vector3.up * 6f, chopperRoot.transform.position, 0.72f));
                }

                if (rotorAudio != null) rotorAudio.volume = Mathf.Lerp(0.14f, 0.42f, u);
                washTick -= dt;
                if (washTick <= 0f)
                {
                    washTick = 0.22f;
                    ProceduralVfxFactory.SpawnFinalSignalSpiral(radioPos + Vector3.up * 2.2f);
                    if (u > 0.45f)
                    {
                        ProceduralVfxFactory.SpawnChopperRotorWash(radioPos + new Vector3(5.5f, 0.35f, 3f));
                    }
                }
                SpinRotors(dt);
                yield return null;
            }

            // Phase 3: Hovering confirmation banner + fade to black -> Victory screen
            if (bannerText != null) bannerText.text = "LAST SIGNAL — RESCUE CONFIRMED";
            ProceduralSfx.PlayAtPoint("victory", radioPos, 0.9f);
            float bt = 0f;
            while (bt < 3.0f)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                bt += dt;
                chopperRoot.transform.position = chopperHover + new Vector3(0f, Mathf.Sin(bt * 2.2f) * 0.35f, 0f);
                if (bannerText != null) bannerText.color = new Color(1f, 0.86f, 0.32f, Mathf.Clamp01(bt / 0.8f));
                SpinRotors(dt);
                yield return null;
            }

            float f = 0f;
            while (f < 1.2f)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                f += dt;
                if (fadeOverlay != null) fadeOverlay.color = new Color(0f, 0f, 0f, Mathf.Clamp01(f / 1.2f));
                if (rotorAudio != null) rotorAudio.volume = Mathf.Lerp(0.42f, 0f, f / 1.2f);
                SpinRotors(dt);
                yield return null;
            }

            if (rotorAudio != null) rotorAudio.Stop();
            if (cam != null)
            {
                if (origParent != null) cam.transform.SetParent(origParent, false);
                cam.transform.localPosition = origLp;
                cam.transform.localRotation = origLr;
            }
            if (cinemaUiRoot != null) Destroy(cinemaUiRoot);

            playing = false;
            onCompleted?.Invoke();
        }

        private void SpinRotors(float dt)
        {
            for (int i = 0; i < mainRotors.Count; i++)
            {
                if (mainRotors[i] != null) mainRotors[i].Rotate(0f, 1520f * dt, 0f, Space.Self);
            }
            for (int i = 0; i < tailRotors.Count; i++)
            {
                if (tailRotors[i] != null) tailRotors[i].Rotate(1850f * dt, 0f, 0f, Space.Self);
            }
        }

        private void BuildEndingUi()
        {
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            cinemaUiRoot = new GameObject("RescueEndingCinemaUI");
            cinemaUiRoot.transform.SetParent(canvas.transform, false);
            RectTransform rt = cinemaUiRoot.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;

            GameObject fGo = new GameObject("Fade");
            fGo.transform.SetParent(cinemaUiRoot.transform, false);
            RectTransform fRt = fGo.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one; fRt.offsetMin = fRt.offsetMax = Vector2.zero;
            fadeOverlay = fGo.AddComponent<Image>();
            fadeOverlay.color = new Color(0f, 0f, 0f, 0f);
            fadeOverlay.raycastTarget = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject bGo = new GameObject("ConfirmedBanner");
            bGo.transform.SetParent(cinemaUiRoot.transform, false);
            RectTransform bRt = bGo.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.12f, 0.45f); bRt.anchorMax = new Vector2(0.88f, 0.65f);
            bRt.offsetMin = bRt.offsetMax = Vector2.zero;
            bannerText = bGo.AddComponent<Text>();
            bannerText.font = font; bannerText.fontSize = 36; bannerText.fontStyle = FontStyle.Bold;
            bannerText.alignment = TextAnchor.MiddleCenter;
            bannerText.color = new Color(1f, 0.86f, 0.32f, 0f);
            bannerText.raycastTarget = false;

            GameObject dGo = new GameObject("Dialogue");
            dGo.transform.SetParent(cinemaUiRoot.transform, false);
            RectTransform dRt = dGo.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.08f, 0.06f); dRt.anchorMax = new Vector2(0.92f, 0.18f);
            dRt.offsetMin = dRt.offsetMax = Vector2.zero;
            dialogueText = dGo.AddComponent<Text>();
            dialogueText.font = font; dialogueText.fontSize = 19; dialogueText.fontStyle = FontStyle.Bold;
            dialogueText.alignment = TextAnchor.MiddleCenter;
            dialogueText.color = new Color(0.86f, 0.96f, 1f);
            dialogueText.raycastTarget = false;
        }

        private void SetDialogue(string s)
        {
            if (dialogueText != null) dialogueText.text = s;
        }

        private void BuildSignalBeam(Vector3 radioPos)
        {
            beamRoot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beamRoot.name = "FinalSignalSkyBeam";
            Collider c = beamRoot.GetComponent<Collider>(); if (c != null) Destroy(c);
            beamRoot.transform.position = radioPos + Vector3.up * 45f;
            beamRoot.transform.localScale = new Vector3(0.55f, 45f, 0.55f);
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material m = new Material(sh);
            m.color = new Color(0.28f, 0.95f, 1f, 0.65f);
            beamRoot.GetComponent<Renderer>().sharedMaterial = m;
        }

        private void BuildRescueChopper()
        {
            mainRotors.Clear();
            tailRotors.Clear();
            chopperRoot = new GameObject("CoastGuard_RescueChopper");

            if (helicopterPrefab != null)
            {
                GameObject model = Instantiate(helicopterPrefab, chopperRoot.transform, false);
                model.name = "RTS_HelicopterModel";
                model.transform.localScale = Vector3.one * 1.45f;
                UpgradeChopperMaterialsToUrp(model);
                DiscoverRotors(model.transform);
            }

            if (chopperRoot.transform.childCount == 0)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material hullMat = new Material(s); hullMat.color = new Color(0.95f, 0.36f, 0.14f);
                Material trimMat = new Material(s); trimMat.color = new Color(0.94f, 0.96f, 0.98f);
                Material darkMat = new Material(s); darkMat.color = new Color(0.14f, 0.16f, 0.20f);

                MakeChopperPart("Cabin", PrimitiveType.Capsule, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(2.2f, 2.8f, 2.2f), hullMat);
                MakeChopperPart("Stripe", PrimitiveType.Cube, new Vector3(0f, 0f, 0f), Vector3.zero, new Vector3(2.25f, 0.35f, 3.6f), trimMat);
                MakeChopperPart("TailBoom", PrimitiveType.Cylinder, new Vector3(0f, 0.3f, -3.9f), new Vector3(90f, 0f, 0f), new Vector3(0.38f, 2.5f, 0.38f), hullMat);
                MakeChopperPart("SkidL", PrimitiveType.Cube, new Vector3(-1.05f, -1.25f, 0f), Vector3.zero, new Vector3(0.14f, 0.14f, 3.8f), darkMat);
                MakeChopperPart("SkidR", PrimitiveType.Cube, new Vector3(1.05f, -1.25f, 0f), Vector3.zero, new Vector3(0.14f, 0.14f, 3.8f), darkMat);

                Transform mr = MakeChopperPart("MainRotorHub", PrimitiveType.Cube, new Vector3(0f, 1.38f, 0f), Vector3.zero, new Vector3(8.5f, 0.08f, 0.28f), darkMat).transform;
                MakeChopperPart("MainRotorCross", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.08f, 8.5f), darkMat, mr);
                mainRotors.Add(mr);
                tailRotors.Add(MakeChopperPart("TailRotor", PrimitiveType.Cube, new Vector3(0.28f, 0.35f, -6.2f), Vector3.zero, new Vector3(0.06f, 1.8f, 0.22f), darkMat).transform);
            }
            else if (mainRotors.Count == 0)
            {
                // Ensure visible spinning rotor disc even if FBX merged rotor geometry into static chassis
                Shader darkShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material bladeMat = new Material(darkShader); bladeMat.color = new Color(0.14f, 0.16f, 0.18f, 0.85f);
                Transform mr = MakeChopperPart("TopRotorBlur", PrimitiveType.Cube, new Vector3(0f, 2.55f, 0.3f), Vector3.zero, new Vector3(7.6f, 0.06f, 0.24f), bladeMat).transform;
                MakeChopperPart("TopRotorCross", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.24f, 0.06f, 7.6f), bladeMat, mr);
                mainRotors.Add(mr);
            }

            // Nose searchlight & port/starboard navigation lights
            GameObject spotGo = new GameObject("ChopperSearchlight");
            spotGo.transform.SetParent(chopperRoot.transform, false);
            spotGo.transform.localPosition = new Vector3(0f, -0.8f, 2.2f);
            spotGo.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
            Light sp = spotGo.AddComponent<Light>();
            sp.type = LightType.Spot;
            sp.color = new Color(1f, 0.96f, 0.85f);
            sp.range = 65f;
            sp.spotAngle = 52f;
            sp.intensity = 16f;
            sp.shadows = LightShadows.None;

            AddNavLight("NavRed", new Vector3(-2.4f, 0.3f, 0f), new Color(1f, 0.18f, 0.12f));
            AddNavLight("NavGreen", new Vector3(2.4f, 0.3f, 0f), new Color(0.20f, 1f, 0.35f));
        }

        private void AddNavLight(string name, Vector3 localPos, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(chopperRoot.transform, false);
            go.transform.localPosition = localPos;
            Light lt = go.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = col;
            lt.range = 9f;
            lt.intensity = 3.2f;
            lt.shadows = LightShadows.None;
        }

        private void DiscoverRotors(Transform t)
        {
            if (t == null) return;
            string n = t.name;
            if (n.IndexOf("tail", StringComparison.OrdinalIgnoreCase) >= 0 &&
                (n.IndexOf("rotor", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("prop", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                tailRotors.Add(t);
            }
            else if (n.IndexOf("rotor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     n.IndexOf("prop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     n.IndexOf("blade", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                mainRotors.Add(t);
            }
            for (int i = 0; i < t.childCount; i++) DiscoverRotors(t.GetChild(i));
        }

        private static void UpgradeChopperMaterialsToUrp(GameObject go)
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
                    Material mat = mats[m];
                    if (mat == null) continue;
                    Texture tex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                    if (tex == null && mat.HasProperty("_MainTex")) tex = mat.GetTexture("_MainTex");

                    if (mat.shader == null || !mat.shader.name.Contains("Universal Render Pipeline"))
                    {
                        mat.shader = urp;
                    }
                    if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    if (mat.HasProperty("_BaseColor"))
                    {
                        Color col = mat.GetColor("_BaseColor");
                        if (col.maxColorComponent < 0.05f || col.a < 0.99f) col = Color.white;
                        else col.a = 1f;
                        mat.SetColor("_BaseColor", col);
                    }
                    if (mat.HasProperty("_Color"))
                    {
                        Color col = mat.GetColor("_Color");
                        if (col.maxColorComponent < 0.05f || col.a < 0.99f) col = Color.white;
                        else col.a = 1f;
                        mat.SetColor("_Color", col);
                    }
                }
            }
        }

        private void PlayChopperRotorAudio()
        {
            rotorAudio = gameObject.AddComponent<AudioSource>();
            rotorAudio.loop = true;
            rotorAudio.spatialBlend = 0f;
            rotorAudio.volume = 0.14f;

            int sr = 22050;
            int len = sr;
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float thump = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI * 11f)), 2.2f); // 11 Hz twin-blade chop
                float turbine = Mathf.Sin(t * 2f * Mathf.PI * 85f) * 0.25f;
                float noise = (Mathf.PerlinNoise(t * 55f, 3.1f) * 2f - 1f) * 0.45f;
                data[i] = Mathf.Clamp((thump * noise * 0.9f) + turbine * 0.4f, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("ChopperRotorLoop", len, 1, sr, false);
            clip.SetData(data, 0);
            rotorAudio.clip = clip;
            rotorAudio.Play();
        }

        private GameObject MakeChopperPart(string n, PrimitiveType pt, Vector3 lp, Vector3 le, Vector3 ls, Material mat, Transform parentOverride = null)
        {
            GameObject go = GameObject.CreatePrimitive(pt);
            go.name = n;
            go.transform.SetParent(parentOverride ?? chopperRoot.transform, false);
            go.transform.localPosition = lp;
            go.transform.localRotation = Quaternion.Euler(le);
            go.transform.localScale = ls;
            Collider c = go.GetComponent<Collider>(); if (c != null) Destroy(c);
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
    }
}
