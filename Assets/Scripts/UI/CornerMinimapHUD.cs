using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Top-right corner tactical Minimap & Supply Crate Locator.
    /// Bakes an accurate coastline/terrain texture once from Terrain.activeTerrain at Start.
    /// Shows player heading, NPCs, Generator/Radio, and once Harbor Master Nolant (or any Nolant NPC)
    /// hands over the Island Supply Map, highlights all uncollected Fuse Crates & Supply Boxes!
    /// Press [M] to toggle Local Zoom <-> Archipelago Overview.
    /// </summary>
    public class CornerMinimapHUD : MonoBehaviour
    {
        private struct MapMarker
        {
            public Transform target;
            public Vector2 staticXZ;
            public Image icon;
            public Text label;
            public Color color;
            public bool isCrate;
            public bool isFuseCrate;
            public bool isDungeonKey;
            public WoodenCrateInteractable crateRef;
            public DungeonKeyPickup keyRef;
        }

        private const int TexSize = 128;
        private const float WorldHalfSpan = 165f; // Covers [-165, +165] across all islands

        private RectTransform panelRt;
        private RawImage terrainMapImage;
        private RectTransform playerArrowRt;
        private Text headerText;
        private Text footerText;
        private Texture2D mapTexture;

        private FirstPersonPlayerController cachedPlayer;
        private bool expandedOverview;
        private float nextMarkerRefresh;
        private float nextRenderTick;

        private readonly List<MapMarker> markers = new List<MapMarker>(32);

        public static CornerMinimapHUD EnsureAttached(Transform gameplayHudRoot)
        {
            if (gameplayHudRoot == null) return null;
            CornerMinimapHUD existing = gameplayHudRoot.GetComponentInChildren<CornerMinimapHUD>(true);
            if (existing != null) return existing;

            GameObject go = new GameObject("CornerMinimapCard");
            go.transform.SetParent(gameplayHudRoot, false);
            return go.AddComponent<CornerMinimapHUD>();
        }

        private void Awake()
        {
            BuildUi();
        }

        private void Start()
        {
            BakeIslandTerrainTexture();
            RefreshWorldMarkers(force: true);
        }

        private void OnDestroy()
        {
            if (mapTexture != null)
            {
                Destroy(mapTexture);
                mapTexture = null;
            }
        }

        private void Update()
        {
            bool toggle = Input.GetKeyDown(KeyCode.M);
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) toggle = true;
#endif
            if (toggle && (GameStateManager.Instance == null || GameStateManager.Instance.IsGameplayInputAllowed))
            {
                expandedOverview = !expandedOverview;
                ProceduralSfx.PlayAtPoint("minigame_tick", Camera.main != null ? Camera.main.transform.position : Vector3.zero, 0.35f);
                UpdateMarkersNow();
            }

            if (Time.unscaledTime >= nextMarkerRefresh)
            {
                nextMarkerRefresh = Time.unscaledTime + 1.5f;
                RefreshWorldMarkers(force: false);
            }

            if (Time.unscaledTime >= nextRenderTick)
            {
                nextRenderTick = Time.unscaledTime + 0.08f;
                UpdateMarkersNow();
            }
        }

        private void BuildUi()
        {
            panelRt = gameObject.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.80f, 0.555f);
            panelRt.anchorMax = new Vector2(0.98f, 0.855f);
            panelRt.offsetMin = panelRt.offsetMax = Vector2.zero;

            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.07f, 0.11f, 0.84f);
            bg.raycastTarget = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Header bar
            GameObject hGo = new GameObject("Header");
            hGo.transform.SetParent(panelRt, false);
            RectTransform hRt = hGo.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.03f, 0.87f);
            hRt.anchorMax = new Vector2(0.97f, 0.99f);
            hRt.offsetMin = hRt.offsetMax = Vector2.zero;
            headerText = hGo.AddComponent<Text>();
            headerText.font = font;
            headerText.fontSize = 13;
            headerText.fontStyle = FontStyle.Bold;
            headerText.color = new Color(0.55f, 0.92f, 1f);
            headerText.alignment = TextAnchor.MiddleCenter;
            headerText.text = "RADAR [M] • LOCAL";
            headerText.raycastTarget = false;

            // Clipped Map Viewport
            GameObject vpGo = new GameObject("MapViewport");
            vpGo.transform.SetParent(panelRt, false);
            RectTransform vpRt = vpGo.AddComponent<RectTransform>();
            vpRt.anchorMin = new Vector2(0.04f, 0.14f);
            vpRt.anchorMax = new Vector2(0.96f, 0.86f);
            vpRt.offsetMin = vpRt.offsetMax = Vector2.zero;
            Image vpImg = vpGo.AddComponent<Image>();
            vpImg.color = new Color(0.05f, 0.16f, 0.28f, 1f);
            vpImg.raycastTarget = false;
            vpGo.AddComponent<RectMask2D>();

            GameObject texGo = new GameObject("TerrainMapTex");
            texGo.transform.SetParent(vpRt, false);
            RectTransform texRt = texGo.AddComponent<RectTransform>();
            texRt.anchorMin = new Vector2(0.5f, 0.5f);
            texRt.anchorMax = new Vector2(0.5f, 0.5f);
            texRt.sizeDelta = new Vector2(360f, 360f);
            terrainMapImage = texGo.AddComponent<RawImage>();
            terrainMapImage.raycastTarget = false;

            // Player directional marker (triangle/box pointer at center)
            GameObject pGo = new GameObject("PlayerArrow");
            pGo.transform.SetParent(vpRt, false);
            playerArrowRt = pGo.AddComponent<RectTransform>();
            playerArrowRt.anchorMin = new Vector2(0.5f, 0.5f);
            playerArrowRt.anchorMax = new Vector2(0.5f, 0.5f);
            playerArrowRt.sizeDelta = new Vector2(11f, 14f);
            Image pImg = pGo.AddComponent<Image>();
            pImg.color = new Color(0.25f, 1f, 0.45f);
            pImg.raycastTarget = false;

            GameObject tipGo = new GameObject("DirTip");
            tipGo.transform.SetParent(playerArrowRt, false);
            RectTransform tipRt = tipGo.AddComponent<RectTransform>();
            tipRt.anchorMin = new Vector2(0.5f, 1f);
            tipRt.anchorMax = new Vector2(0.5f, 1f);
            tipRt.sizeDelta = new Vector2(4f, 7f);
            tipRt.anchoredPosition = new Vector2(0f, 3f);
            Image tipImg = tipGo.AddComponent<Image>();
            tipImg.color = Color.white;
            tipImg.raycastTarget = false;

            // Footer legend
            GameObject fGo = new GameObject("Footer");
            fGo.transform.SetParent(panelRt, false);
            RectTransform fRt = fGo.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.02f, 0.01f);
            fRt.anchorMax = new Vector2(0.98f, 0.13f);
            fRt.offsetMin = fRt.offsetMax = Vector2.zero;
            footerText = fGo.AddComponent<Text>();
            footerText.font = font;
            footerText.fontSize = 11;
            footerText.fontStyle = FontStyle.Bold;
            footerText.color = new Color(0.95f, 0.85f, 0.45f);
            footerText.alignment = TextAnchor.MiddleCenter;
            footerText.text = "Talk to Harbor Master [E] for Crate Map";
            footerText.raycastTarget = false;
        }

        private void BakeIslandTerrainTexture()
        {
            if (terrainMapImage == null) return;
            mapTexture = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, mipChain: false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Terrain terrain = Terrain.activeTerrain;
            Color32[] pixels = new Color32[TexSize * TexSize];

            for (int y = 0; y < TexSize; y++)
            {
                float worldZ = Mathf.Lerp(-WorldHalfSpan, WorldHalfSpan, y / (float)(TexSize - 1));
                for (int x = 0; x < TexSize; x++)
                {
                    float worldX = Mathf.Lerp(-WorldHalfSpan, WorldHalfSpan, x / (float)(TexSize - 1));
                    float h = terrain != null
                        ? terrain.SampleHeight(new Vector3(worldX, 0f, worldZ)) + terrain.transform.position.y
                        : -0.5f;

                    Color c;
                    if (h < -0.35f) c = new Color(0.05f, 0.18f, 0.34f);
                    else if (h < 0.05f) c = new Color(0.11f, 0.42f, 0.56f);
                    else if (h < 0.78f) c = new Color(0.76f, 0.66f, 0.42f); // Sandy beach
                    else if (h < 4.5f) c = new Color(0.20f, 0.48f, 0.22f);  // Jungle green
                    else c = new Color(0.38f, 0.36f, 0.34f);                // Highlands / cliffs

                    pixels[y * TexSize + x] = c;
                }
            }

            mapTexture.SetPixels32(pixels);
            mapTexture.Apply();
            terrainMapImage.texture = mapTexture;
        }

        private void RefreshWorldMarkers(bool force)
        {
            if (terrainMapImage == null) return;
            Transform vp = terrainMapImage.transform.parent;
            if (vp == null) return;

            if (force || markers.Count == 0)
            {
                ClearMarkers();

                // 1. Supply Crates & Fuse Locations (shown once NPC grants map!)
                WoodenCrateInteractable[] crates = FindObjectsByType<WoodenCrateInteractable>();
                for (int i = 0; i < crates.Length; i++)
                {
                    WoodenCrateInteractable cr = crates[i];
                    if (cr == null || cr.IsOpened) continue;
                    bool isFuse = cr.ContainedItem == ItemId.Fuse;
                    bool isCriticalPart = cr.ContainedItem == ItemId.PowerCell || cr.ContainedItem == ItemId.RadioModule || cr.ContainedItem == ItemId.CableConnector;
                    Color col = isFuse
                        ? new Color(1f, 0.85f, 0.18f)
                        : (isCriticalPart ? new Color(0.28f, 0.88f, 1f) : new Color(1f, 0.55f, 0.22f));
                    string tag = isFuse ? "FUSE" : (isCriticalPart ? CollectibleItem.FormatItemName(cr.ContainedItem).Split(' ')[0].ToUpperInvariant() : "BOX");
                    AddMarker(vp, cr.transform, tag, col, isFuse ? 11f : 8f, isCrate: true, isFuseCrate: isFuse, crateRef: cr);
                }

                // 2. NPCs (Harbor Master highlighted so player sees where to get the map!)
                NpcQuestGiver[] npcs = FindObjectsByType<NpcQuestGiver>();
                for (int i = 0; i < npcs.Length; i++)
                {
                    if (npcs[i] == null) continue;
                    bool harbor = npcs[i].name.IndexOf("Harbor", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  npcs[i].name.IndexOf("Captain", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    AddMarker(vp, npcs[i].transform, harbor ? "MAP" : "NPC",
                        harbor ? new Color(0.32f, 1f, 0.92f) : new Color(0.55f, 0.82f, 1f), harbor ? 10f : 7f);
                }

                // 3. Key Infrastructure (Generator, Radio, Boat)
                GeneratorStation gen = FindAnyObjectByType<GeneratorStation>();
                if (gen != null) AddMarker(vp, gen.transform, "GEN", new Color(0.45f, 1f, 0.45f), 9f);

                MilitaryRadioStation radio = FindAnyObjectByType<MilitaryRadioStation>();
                if (radio != null) AddMarker(vp, radio.transform, "RAD", new Color(0.35f, 0.85f, 1f), 9f);

                IslandBoatController boat = FindAnyObjectByType<IslandBoatController>();
                if (boat != null) AddMarker(vp, boat.transform, "BOAT", Color.white, 8f);

                // 4. Dungeon Catacombs Key
                DungeonKeyPickup key = FindAnyObjectByType<DungeonKeyPickup>();
                if (key != null) AddMarker(vp, key.transform, "KEY", new Color(1f, 0.88f, 0.25f), 11f, isDungeonKey: true, keyRef: key);
            }
        }

        private void AddMarker(
            Transform parent, Transform target, string tag, Color color, float size,
            bool isCrate = false, bool isFuseCrate = false, WoodenCrateInteractable crateRef = null,
            bool isDungeonKey = false, DungeonKeyPickup keyRef = null)
        {
            GameObject go = new GameObject("MapPin_" + tag);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;

            Text lbl = null;
            if (tag == "FUSE" || tag == "GEN" || tag == "RAD" || tag == "MAP" || tag == "KEY" || tag == "CELL" || tag == "RADIO")
            {
                GameObject tGo = new GameObject("Lbl");
                tGo.transform.SetParent(rt, false);
                RectTransform tRt = tGo.AddComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.5f, 0.5f);
                tRt.anchorMax = new Vector2(0.5f, 0.5f);
                tRt.sizeDelta = new Vector2(46f, 14f);
                tRt.anchoredPosition = new Vector2(0f, size * 0.5f + 7f);
                lbl = tGo.AddComponent<Text>();
                lbl.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                lbl.fontSize = 10;
                lbl.fontStyle = FontStyle.Bold;
                lbl.alignment = TextAnchor.MiddleCenter;
                lbl.color = color;
                lbl.text = tag;
                lbl.raycastTarget = false;
            }

            markers.Add(new MapMarker
            {
                target = target,
                staticXZ = target != null ? new Vector2(target.position.x, target.position.z) : Vector2.zero,
                icon = img,
                label = lbl,
                color = color,
                isCrate = isCrate,
                isFuseCrate = isFuseCrate,
                crateRef = crateRef,
                isDungeonKey = isDungeonKey,
                keyRef = keyRef
            });
        }

        private void ClearMarkers()
        {
            for (int i = 0; i < markers.Count; i++)
            {
                if (markers[i].icon != null) Destroy(markers[i].icon.gameObject);
            }
            markers.Clear();
        }

        private void UpdateMarkersNow()
        {
            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonPlayerController>();
            if (cachedPlayer == null || terrainMapImage == null) return;

            CampaignStoryManager story = CampaignStoryManager.Instance;
            bool hasMap = story != null && story.HasSupplyMap;
            bool inDungeon = DungeonLevelManager.Instance != null && DungeonLevelManager.Instance.IsPlayerInsideDungeon;

            if (headerText != null)
            {
                headerText.text = inDungeon
                    ? $"DUNGEON FLOOR {DungeonLevelManager.Instance.CurrentFloor} RADAR [M]"
                    : (expandedOverview ? "ARCHIPELAGO MAP [M] • FULL" : "ISLAND RADAR [M] • CRATES");
            }

            if (footerText != null)
            {
                if (inDungeon)
                {
                    footerText.text = DungeonLevelManager.Instance.HasCatacombsKey
                        ? "Key Held • Descend to Floor 4 Dragon & Vault"
                        : "KEY = Gold Pin • Stay Quiet Near Dragon";
                }
                else
                {
                    footerText.text = hasMap
                        ? "Gold=FUSE  Cyan=PARTS  Orange=CRATE  Green=GEN"
                        : "Meet Harbor Master Nolant [E] for Crate/Fuse Map!";
                }
            }

            RectTransform vpRt = terrainMapImage.transform.parent as RectTransform;
            float vpW = vpRt != null ? Mathf.Max(60f, vpRt.rect.width) : 220f;
            float vpH = vpRt != null ? Mathf.Max(60f, vpRt.rect.height) : 200f;
            float vpHalf = Mathf.Min(vpW, vpH) * 0.48f;

            Vector3 pPos = cachedPlayer.transform.position;
            float viewHalfMeters = inDungeon ? 32f : (expandedOverview ? WorldHalfSpan : 48f);

            // Position & scale baked terrain texture around player center (or dungeon center)
            terrainMapImage.enabled = !inDungeon;
            if (!inDungeon)
            {
                float fullPixelSpan = (WorldHalfSpan / viewHalfMeters) * (vpHalf * 2f);
                RectTransform texRt = terrainMapImage.rectTransform;
                texRt.sizeDelta = new Vector2(fullPixelSpan, fullPixelSpan);

                float pxPerMeter = fullPixelSpan / (WorldHalfSpan * 2f);
                Vector2 centerCenter = new Vector2(-pPos.x * pxPerMeter, -pPos.z * pxPerMeter);
                texRt.anchoredPosition = expandedOverview ? Vector2.zero : centerCenter;
            }

            // Player arrow
            if (playerArrowRt != null)
            {
                playerArrowRt.anchoredPosition = expandedOverview && !inDungeon
                    ? WorldToViewportOffset(pPos, Vector3.zero, viewHalfMeters, vpHalf)
                    : Vector2.zero;
                playerArrowRt.localRotation = Quaternion.Euler(0f, 0f, -cachedPlayer.transform.eulerAngles.y);
                playerArrowRt.SetAsLastSibling();
            }

            Vector3 mapCenterWorld = (expandedOverview && !inDungeon) ? Vector3.zero : pPos;

            for (int i = 0; i < markers.Count; i++)
            {
                MapMarker m = markers[i];
                if (m.icon == null) continue;

                bool alive = m.target != null && m.target.gameObject.activeInHierarchy;
                if (m.isCrate && (m.crateRef == null || m.crateRef.IsOpened)) alive = false;
                if (m.isDungeonKey && m.keyRef == null) alive = false;

                // Show crates/fuse icons after Harbor Master Nolant gives you the Supply Map!
                // (Also always show MAP icon on Harbor Master until obtained.)
                bool visible = alive;
                if (m.isCrate && !hasMap) visible = false;
                if (inDungeon && !m.isDungeonKey && !m.isCrate) visible = false;

                m.icon.gameObject.SetActive(visible);
                if (!visible) continue;

                Vector3 world = m.target.position;
                Vector2 offset = WorldToViewportOffset(world, mapCenterWorld, viewHalfMeters, vpHalf);

                // Clamp key objectives to viewport perimeter so direction is always readable!
                if (m.isFuseCrate || m.isDungeonKey || m.icon.gameObject.name.Contains("MAP"))
                {
                    offset.x = Mathf.Clamp(offset.x, -vpW * 0.45f, vpW * 0.45f);
                    offset.y = Mathf.Clamp(offset.y, -vpH * 0.45f, vpH * 0.45f);
                }

                m.icon.rectTransform.anchoredPosition = offset;
                if (m.isFuseCrate)
                {
                    float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 5.2f);
                    m.icon.color = m.color * pulse;
                }
            }
        }

        private static Vector2 WorldToViewportOffset(Vector3 world, Vector3 center, float halfMeters, float vpHalfPixels)
        {
            float nx = (world.x - center.x) / Mathf.Max(1f, halfMeters);
            float nz = (world.z - center.z) / Mathf.Max(1f, halfMeters);
            return new Vector2(nx * vpHalfPixels, nz * vpHalfPixels);
        }
    }
}
