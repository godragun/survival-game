using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Interactive Firearm Crafting Bench operated beside Smith Nolant on Iron Ridge Island.
    /// Allows forging Weapon Frames, Barrel/Trigger sub-parts, assembling the Iron Ridge Rifle,
    /// and crafting Rifle Ammunition from mined Iron/Cobalt + Scrap Metal.
    /// </summary>
    public class WeaponCraftingStation : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => "Smith Nolant's Weapon Bench — Forge Iron Ridge Rifle & Ammo [E]";

        public bool CanInteract(PlayerInteractor interactor) => interactor != null && interactor.Inventory != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            WeaponCraftingOverlay overlay = WeaponCraftingOverlay.EnsureOnCanvas();
            overlay?.Open(interactor, transform.position);
        }
    }

    public class WeaponCraftingOverlay : MonoBehaviour
    {
        public static WeaponCraftingOverlay Instance { get; private set; }

        private GameObject backdrop;
        private Text statusText;
        private Text matsText;
        private Button assembleRifleBtn;
        private PlayerInteractor activeInteractor;
        private bool isOpen;
        private bool uiBuilt;

        public bool IsOpen => isOpen;

        public static WeaponCraftingOverlay EnsureOnCanvas()
        {
            if (Instance != null)
            {
                Instance.EnsureBuilt();
                return Instance;
            }

            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return null;

            WeaponCraftingOverlay existing = canvas.GetComponent<WeaponCraftingOverlay>() ?? canvas.gameObject.AddComponent<WeaponCraftingOverlay>();
            Instance = existing;
            existing.EnsureBuilt();
            existing.Close(silent: true);
            return existing;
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

        private void Update()
        {
            if (!isOpen) return;
            bool esc = Input.GetKeyDown(KeyCode.Escape);
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) esc = true;
#endif
            if (esc) Close(silent: false);
        }

        public void Open(PlayerInteractor interactor, Vector3 benchPos)
        {
            if (GameStateManager.Instance != null &&
                (GameStateManager.Instance.CurrentState == GameState.Victory ||
                 GameStateManager.Instance.CurrentState == GameState.GameOver))
            {
                return;
            }

            EnsureBuilt();
            activeInteractor = interactor;
            isOpen = true;
            backdrop.SetActive(true);
            backdrop.transform.SetAsLastSibling();
            if (statusText != null) statusText.text = "Forge weapon components, assemble the Iron Ridge Rifle, and craft Ammunition!";
            RefreshUi();
            GameStateManager.Instance?.EnterMiniGame();
            VoiceAndEffortAudio.PlayNpcGreeting(benchPos);
        }

        public void Close(bool silent)
        {
            bool wasOpen = isOpen || (backdrop != null && backdrop.activeSelf);
            isOpen = false;
            if (backdrop != null) backdrop.SetActive(false);
            if (!wasOpen) return;

            if (!silent) ProceduralSfx.PlayAtPoint("minigame_tick", Vector3.zero, 0.4f);
            GameStateManager.Instance?.ExitMiniGame(GameState.Exploring);
        }

        private void EnsureBuilt()
        {
            if (uiBuilt) return;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            backdrop = CreatePanel(transform, "WeaponCraftingBackdrop", Vector2.zero, Vector2.one, new Color(0.03f, 0.04f, 0.06f, 0.80f));
            GameObject win = CreatePanel(backdrop.transform, "Window", new Vector2(0.15f, 0.11f), new Vector2(0.85f, 0.90f), new Color(0.08f, 0.11f, 0.15f, 0.98f));

            Text title = CreateText(win.transform, "Title", "SMITH NOLANT — IRON RIDGE DRAGON SLAYER WORKBENCH", font, 21, FontStyle.Bold, new Color(1f, 0.74f, 0.28f), new Vector2(0.04f, 0.89f), new Vector2(0.82f, 0.97f));
            title.alignment = TextAnchor.MiddleLeft;

            CreateBtn(win.transform, "CloseBtn", "Close [Esc]", font, new Vector2(0.84f, 0.89f), new Vector2(0.96f, 0.97f), new Color(0.55f, 0.20f, 0.20f), () => Close(false));

            CreateText(win.transform, "PreviewBanner",
                "WEAPON PREVIEW: IRON RIDGE DRAGON SLAYER  |  100 DMG • Simplified 1-Step Forging",
                font, 14, FontStyle.Bold, new Color(1f, 0.86f, 0.42f), new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.88f));

            matsText = CreateText(win.transform, "Mats", "", font, 14, FontStyle.Bold, new Color(0.72f, 0.95f, 1f), new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.81f));
            statusText = CreateText(win.transform, "Status", "", font, 14, FontStyle.Normal, new Color(0.92f, 0.94f, 0.96f), new Vector2(0.04f, 0.64f), new Vector2(0.96f, 0.71f));

            assembleRifleBtn = CreateBtn(win.transform, "AssembleRifle", "1. FORGE IRON RIDGE DRAGON SLAYER (4 Iron Ingots + 2 Scrap + 2 Wood -> +12 Ammo)", font, new Vector2(0.06f, 0.46f), new Vector2(0.94f, 0.60f), new Color(0.58f, 0.34f, 0.12f), AssembleRifle);

            CreateBtn(win.transform, "CraftAmmoIron", "2a. Craft Ammo x12 (1 Iron Ingot + 1 Scrap Metal)", font, new Vector2(0.06f, 0.30f), new Vector2(0.49f, 0.42f), new Color(0.24f, 0.46f, 0.32f), CraftIronAmmo);
            CreateBtn(win.transform, "CraftAmmoCobalt", "2b. Craft Cobalt Rounds x14 (1 Cobalt + 1 Scrap)", font, new Vector2(0.51f, 0.30f), new Vector2(0.94f, 0.42f), new Color(0.20f, 0.42f, 0.52f), CraftCobaltAmmo);

            CreateBtn(win.transform, "CraftPistol", "3a. Tactical Pistol (2 Ingot + 1 Scrap)", font, new Vector2(0.06f, 0.10f), new Vector2(0.34f, 0.24f), new Color(0.32f, 0.36f, 0.46f), () => CraftSidearm(ItemId.TacticalPistol, 2, 1, 0, "Tactical Pistol"));
            CreateBtn(win.transform, "CraftShotgun", "3b. Pump Shotgun (3 Ingot + 2 Scrap)", font, new Vector2(0.36f, 0.10f), new Vector2(0.64f, 0.24f), new Color(0.40f, 0.32f, 0.26f), () => CraftSidearm(ItemId.PumpShotgun, 3, 2, 0, "Pump Shotgun"));
            CreateBtn(win.transform, "CraftAssault", "3c. Assault Rifle (3 Ingot + 1 Cobalt)", font, new Vector2(0.66f, 0.10f), new Vector2(0.94f, 0.24f), new Color(0.24f, 0.42f, 0.36f), () => CraftSidearm(ItemId.AssaultRifle, 3, 0, 1, "Assault Rifle"));

            backdrop.SetActive(false);
            uiBuilt = true;
        }

        private InventorySystem GetInv() => activeInteractor != null ? activeInteractor.Inventory : FindAnyObjectByType<InventorySystem>();

        private void CraftFrame()
        {
            InventorySystem inv = GetInv();
            if (inv == null || !inv.HasItem(ItemId.IronIngot, 2) || !inv.HasItem(ItemId.ScrapMetal, 2))
            {
                statusText.text = "Need 2 Iron Ingots + 2 Scrap Metal to forge Weapon Frame!";
                ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.4f);
                return;
            }
            inv.RemoveItemAmount(ItemId.IronIngot, 2);
            inv.RemoveItemAmount(ItemId.ScrapMetal, 2);
            inv.AddItemAmount(ItemId.WeaponFrame, 1);
            statusText.text = "Forged Weapon Frame! Now gather or craft a Barrel & Trigger to assemble the Rifle.";
            PlayForgeFeedback();
            RefreshUi();
        }

        private void CraftBarrel()
        {
            InventorySystem inv = GetInv();
            if (inv == null || !inv.HasItem(ItemId.CobaltOre, 2) || !inv.HasItem(ItemId.IronIngot, 2))
            {
                statusText.text = "Need 2 Cobalt Ore + 2 Iron Ingots to mill the Dragon-Bore Barrel (mine inside Iron Ridge Mine)!";
                ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.4f);
                return;
            }
            inv.RemoveItemAmount(ItemId.CobaltOre, 2);
            inv.RemoveItemAmount(ItemId.IronIngot, 2);
            inv.AddItemAmount(ItemId.WeaponBarrel, 1);
            statusText.text = "Milled Dragon-Bore Rifled Barrel!";
            PlayForgeFeedback();
            RefreshUi();
        }

        private void CraftTrigger()
        {
            InventorySystem inv = GetInv();
            if (inv == null || !inv.HasItem(ItemId.IronIngot, 1) || !inv.HasItem(ItemId.ScrapMetal, 2))
            {
                statusText.text = "Need 1 Iron Ingot + 2 Scrap Metal for Trigger Assembly!";
                ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.4f);
                return;
            }
            inv.RemoveItemAmount(ItemId.IronIngot, 1);
            inv.RemoveItemAmount(ItemId.ScrapMetal, 2);
            inv.AddItemAmount(ItemId.TriggerAssembly, 1);
            statusText.text = "Built Trigger Assembly!";
            PlayForgeFeedback();
            RefreshUi();
        }

        private void AssembleRifle()
        {
            InventorySystem inv = GetInv();
            if (inv == null) return;
            if (inv.HasItem(ItemId.IronRidgeRifle))
            {
                statusText.text = "You already forged the Iron Ridge Dragon Slayer! Press [5] in gameplay to equip it.";
                return;
            }

            if (!inv.HasItem(ItemId.IronIngot, 4) || !inv.HasItem(ItemId.ScrapMetal, 2) || !inv.HasItem(ItemId.Wood, 2))
            {
                statusText.text = "Missing ingredients: Need 4 Iron Ingots, 2 Scrap Metal & 2 Wood!";
                ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.4f);
                return;
            }

            inv.RemoveItemAmount(ItemId.IronIngot, 4);
            inv.RemoveItemAmount(ItemId.ScrapMetal, 2);
            inv.RemoveItemAmount(ItemId.Wood, 2);
            inv.AddItem(ItemId.IronRidgeRifle);
            inv.AddItemAmount(ItemId.RifleAmmo, 12);

            FirearmController gun = FindAnyObjectByType<FirearmController>();
            gun?.RestoreMagazine(8);
            gun?.EquipRifle(true);

            CampaignStoryManager.Instance?.NotifyRifleCrafted();
            FindAnyObjectByType<ObjectiveTracker>()?.ShowTransientMessage(
                "Forged IRON RIDGE DRAGON SLAYER (+12 Rounds)! Press [5] Gun / [1-4/X] Sword!", 4.2f);
            statusText.text = "FORGED IRON RIDGE DRAGON SLAYER (100%)! Loaded +12 rounds. Close [Esc] and press [5]!";
            PlayForgeFeedback();
            RefreshUi();
        }

        private void CraftIronAmmo()
        {
            InventorySystem inv = GetInv();
            if (inv == null || !inv.HasItem(ItemId.IronIngot, 1) || !inv.HasItem(ItemId.ScrapMetal, 1))
            {
                statusText.text = "Need 1 Iron Ingot + 1 Scrap Metal for +10 Rifle Ammo!";
                ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.4f);
                return;
            }
            inv.RemoveItemAmount(ItemId.IronIngot, 1);
            inv.RemoveItemAmount(ItemId.ScrapMetal, 1);
            inv.AddItemAmount(ItemId.RifleAmmo, 10);
            statusText.text = "Crafted +10 Rifle Ammo rounds!";
            PlayForgeFeedback();
            RefreshUi();
        }

        private void CraftCobaltAmmo()
        {
            InventorySystem inv = GetInv();
            if (inv == null || !inv.HasItem(ItemId.CobaltOre, 1) || !inv.HasItem(ItemId.ScrapMetal, 1))
            {
                statusText.text = "Need 1 Cobalt Ore + 1 Scrap Metal for +12 Rifle Ammo!";
                ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.4f);
                return;
            }
            inv.RemoveItemAmount(ItemId.CobaltOre, 1);
            inv.RemoveItemAmount(ItemId.ScrapMetal, 1);
            inv.AddItemAmount(ItemId.RifleAmmo, 12);
            statusText.text = "Crafted +12 Cobalt-Tipped Rifle Rounds!";
            PlayForgeFeedback();
            RefreshUi();
        }

        private void CraftSidearm(ItemId gunId, int ingots, int scrap, int cobalt, string label)
        {
            InventorySystem inv = GetInv();
            if (inv == null) return;
            if (inv.HasItem(gunId))
            {
                statusText.text = $"You already crafted the {label}! Press [5] to cycle guns.";
                return;
            }
            if ((ingots > 0 && !inv.HasItem(ItemId.IronIngot, ingots)) ||
                (scrap > 0 && !inv.HasItem(ItemId.ScrapMetal, scrap)) ||
                (cobalt > 0 && !inv.HasItem(ItemId.CobaltOre, cobalt)))
            {
                statusText.text = $"Need {ingots} Iron Ingots, {scrap} Scrap Metal, {cobalt} Cobalt Ore for {label}!";
                ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.4f);
                return;
            }
            if (ingots > 0) inv.RemoveItemAmount(ItemId.IronIngot, ingots);
            if (scrap > 0) inv.RemoveItemAmount(ItemId.ScrapMetal, scrap);
            if (cobalt > 0) inv.RemoveItemAmount(ItemId.CobaltOre, cobalt);
            inv.AddItem(gunId);
            inv.AddItemAmount(ItemId.RifleAmmo, 8);
            statusText.text = $"Forged {label} (+8 Rounds)! Press [5] to equip & cycle firearms!";
            PlayForgeFeedback();
            RefreshUi();
        }

        private static void PlayForgeFeedback()
        {
            ProceduralSfx.PlayAtPoint("anvil", Vector3.zero, 0.8f);
            VoiceAndEffortAudio.PlayNpcTradeSuccess(Vector3.zero);
        }

        private void RefreshUi()
        {
            InventorySystem inv = GetInv();
            if (inv == null) return;
            matsText.text =
                $"Iron Ingots:{inv.GetCount(ItemId.IronIngot)}  |  Scrap Metal:{inv.GetCount(ItemId.ScrapMetal)}  |  Cobalt:{inv.GetCount(ItemId.CobaltOre)}  |  Wood:{inv.GetCount(ItemId.Wood)}  |  Ammo:{inv.GetCount(ItemId.RifleAmmo)}";
            if (assembleRifleBtn != null)
            {
                bool owned = inv.HasItem(ItemId.IronRidgeRifle);
                bool ready = inv.HasItem(ItemId.IronIngot, 4) && inv.HasItem(ItemId.ScrapMetal, 2) && inv.HasItem(ItemId.Wood, 2);
                assembleRifleBtn.interactable = !owned;
                Text t = assembleRifleBtn.GetComponentInChildren<Text>();
                if (t != null) t.text = owned
                    ? "IRON RIDGE DRAGON SLAYER — FORGED (Equip [5])"
                    : (ready ? "1. FORGE IRON RIDGE DRAGON SLAYER [READY — CLICK]" : "1. FORGE IRON RIDGE DRAGON SLAYER (4 Ingots + 2 Scrap + 2 Wood)");
            }
        }

        private static GameObject CreatePanel(Transform p, string n, Vector2 min, Vector2 max, Color c)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(p, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>(); img.color = c;
            return go;
        }

        private static Text CreateText(Transform p, string n, string txt, Font f, int sz, FontStyle st, Color c, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(p, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
            Text t = go.AddComponent<Text>();
            t.font = f; t.text = txt; t.fontSize = sz; t.fontStyle = st; t.color = c;
            t.alignment = TextAnchor.MiddleLeft;
            return t;
        }

        private static Button CreateBtn(Transform p, string n, string lbl, Font f, Vector2 min, Vector2 max, Color c, UnityEngine.Events.UnityAction act)
        {
            GameObject go = CreatePanel(p, n, min, max, c);
            Button b = go.AddComponent<Button>();
            b.onClick.AddListener(act);
            Text t = CreateText(go.transform, "L", lbl, f, 15, FontStyle.Bold, Color.white, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));
            t.alignment = TextAnchor.MiddleCenter;
            return b;
        }
    }
}
