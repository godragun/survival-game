using System;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Gamora.LastSignal
{
    /// <summary>
    /// Interactive island Merchant NPC where players sell Fish, Ore, Ingots, Meat, and Pelts
    /// for Gold Coins, and purchase permanent Sword/Boat/Armor upgrades or supplies.
    /// </summary>
    public class NpcTrader : MonoBehaviour, IInteractable
    {
        [SerializeField] private string traderName = "Merchant Priya";

        public string InteractionPrompt => $"Trade with {traderName} (Buy Upgrades / Sell Loot) [E]";

        public void Configure(string displayName)
        {
            traderName = displayName;
        }

        private void Start()
        {
            NpcCharacterVisual vis = GetComponent<NpcCharacterVisual>();
            vis?.SetMarkerColor(new Color(0.24f, 0.92f, 1f));
        }

        public bool CanInteract(PlayerInteractor interactor) => interactor != null;

        public void Interact(PlayerInteractor interactor)
        {
            if (interactor == null) return;
            TraderShopOverlay overlay = TraderShopOverlay.EnsureOnCanvas();
            if (overlay != null)
            {
                overlay.OpenShop(traderName, interactor);
            }
        }
    }

    public class TraderShopOverlay : MonoBehaviour
    {
        public static TraderShopOverlay Instance { get; private set; }

        private GameObject backdrop;
        private Text titleText;
        private Text coinsText;
        private Text statusText;
        private Button swordUpgradeBtn;
        private Button boatUpgradeBtn;
        private Button vestUpgradeBtn;
        private PlayerInteractor activeInteractor;
        private bool isOpen;
        private bool uiBuilt;

        private bool swordUpgraded;
        private bool boatUpgraded;
        private bool vestUpgraded;

        public bool IsOpen => isOpen;

        public static TraderShopOverlay EnsureOnCanvas()
        {
            if (Instance != null)
            {
                Instance.EnsureBuilt();
                return Instance;
            }

            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return null;

            TraderShopOverlay existing = canvas.GetComponent<TraderShopOverlay>() ?? canvas.gameObject.AddComponent<TraderShopOverlay>();
            Instance = existing;
            existing.EnsureBuilt();
            existing.CloseShop(silent: true);
            return existing;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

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
            if (esc)
            {
                CloseShop(silent: false);
            }
        }

        public void OpenShop(string traderTitle, PlayerInteractor interactor)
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
            if (titleText != null) titleText.text = $"{traderTitle.ToUpperInvariant()} — ISLAND TRADING POST";
            if (statusText != null) statusText.text = "Sell Fish, Iron Ore, Ingots, Meat & Pelts for Gold Coins — or buy Gear Upgrades!";
            backdrop.SetActive(true);
            backdrop.transform.SetAsLastSibling();
            RefreshUi();
            GameStateManager.Instance?.EnterMiniGame();
            VoiceAndEffortAudio.PlayNpcGreeting(activeInteractor != null ? activeInteractor.transform.position : Vector3.zero);
        }

        public void CloseShop(bool silent)
        {
            bool wasOpen = isOpen || (backdrop != null && backdrop.activeSelf);
            isOpen = false;
            if (backdrop != null) backdrop.SetActive(false);
            if (!wasOpen) return;

            if (!silent)
            {
                VoiceAndEffortAudio.PlayNpcFarewell(activeInteractor != null ? activeInteractor.transform.position : Vector3.zero);
            }
            if (GameStateManager.Instance != null && GameStateManager.Instance.IsInMiniGame)
            {
                GameStateManager.Instance.ExitMiniGame(GameState.Exploring);
            }
        }

        private void EnsureBuilt()
        {
            if (uiBuilt && backdrop != null) return;
            Canvas canvas = GetComponent<Canvas>() ?? GetComponentInParent<Canvas>() ?? FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            backdrop = CreatePanel(canvas.transform, "TraderShopBackdrop", Vector2.zero, Vector2.one, new Color(0.02f, 0.04f, 0.07f, 0.80f));
            GameObject win = CreatePanel(backdrop.transform, "ShopWindow", new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.90f), new Color(0.07f, 0.10f, 0.14f, 0.97f));

            titleText = CreateText(win.transform, "Title", "ISLAND TRADING POST", font, 24, FontStyle.Bold, new Color(1f, 0.90f, 0.45f), new Vector2(0.03f, 0.89f), new Vector2(0.68f, 0.98f));
            coinsText = CreateText(win.transform, "Coins", "Gold Coins: 0g", font, 22, FontStyle.Bold, new Color(0.45f, 1f, 0.65f), new Vector2(0.66f, 0.89f), new Vector2(0.86f, 0.98f));
            coinsText.alignment = TextAnchor.MiddleRight;

            CreateActionButton(win.transform, "CloseBtn", "Close [Esc]", font, new Vector2(0.88f, 0.90f), new Vector2(0.97f, 0.97f), new Color(0.55f, 0.20f, 0.20f), () => CloseShop(false));

            statusText = CreateText(win.transform, "Status", "", font, 16, FontStyle.Normal, new Color(0.84f, 0.92f, 0.96f), new Vector2(0.03f, 0.81f), new Vector2(0.97f, 0.89f));

            // Left Column: SELL LOOT
            CreateText(win.transform, "SellHeader", "SELL GATHERED LOOT FOR GOLD COINS", font, 18, FontStyle.Bold, new Color(1f, 0.78f, 0.36f), new Vector2(0.03f, 0.73f), new Vector2(0.48f, 0.80f));

            CreateSellRow(win.transform, "SellRawFish", "Sell Raw Fish (+15g each)", ItemId.RawFish, 15, font, 0.65f, 0.056f);
            CreateSellRow(win.transform, "SellCookedFish", "Sell Cooked Fish (+28g each)", ItemId.CookedFish, 28, font, 0.585f, 0.056f);
            CreateSellRow(win.transform, "SellOre", "Sell Iron/Cobalt Ore (+18/+26g)", ItemId.IronOre, 18, font, 0.52f, 0.056f);
            CreateSellRow(win.transform, "SellIngot", "Sell Iron Ingot (+42g) / Emerald (+38g)", ItemId.IronIngot, 42, font, 0.455f, 0.056f);
            CreateSellRow(win.transform, "SellMeat", "Sell Raw/Cooked Meat (+20/38g)", ItemId.RawMeat, 20, font, 0.39f, 0.056f);
            CreateSellRow(win.transform, "SellPelt", "Sell Leather Pelt (+34g each)", ItemId.LeatherPelt, 34, font, 0.325f, 0.056f);
            CreateSellRow(win.transform, "SellMango", "Sell Mango (+12g) / Egg (+10g)", ItemId.Mango, 12, font, 0.26f, 0.056f);
            CreateSellRow(win.transform, "SellScrap", "Sell Scrap Metal (+10g each)", ItemId.ScrapMetal, 10, font, 0.195f, 0.056f);

            CreateActionButton(win.transform, "SellAllBtn", "SELL ALL TRADE LOOT AT ONCE", font, new Vector2(0.03f, 0.05f), new Vector2(0.48f, 0.16f), new Color(0.18f, 0.56f, 0.34f), SellAllTradeLoot);

            // Right Column: BUY UPGRADES, FIREARM PARTS & SUPPLIES
            CreateText(win.transform, "BuyHeader", "BUY GEAR UPGRADES, AMMO & PARTS", font, 18, FontStyle.Bold, new Color(0.42f, 0.92f, 1f), new Vector2(0.52f, 0.73f), new Vector2(0.97f, 0.80f));

            swordUpgradeBtn = CreateActionButton(win.transform, "BuySword", "Forged Steel Sword (+45% Dmg) — 110g", font, new Vector2(0.52f, 0.635f), new Vector2(0.97f, 0.71f), new Color(0.22f, 0.38f, 0.62f), BuySwordUpgrade);
            boatUpgradeBtn = CreateActionButton(win.transform, "BuyBoat", "Twin-Hull Boat Motor (+40% Speed) — 95g", font, new Vector2(0.52f, 0.545f), new Vector2(0.97f, 0.62f), new Color(0.20f, 0.44f, 0.58f), BuyBoatUpgrade);
            vestUpgradeBtn = CreateActionButton(win.transform, "BuyVest", "Reinforced Armor Vest (+40 Max HP) — 100g", font, new Vector2(0.52f, 0.455f), new Vector2(0.97f, 0.53f), new Color(0.30f, 0.46f, 0.32f), BuyVestUpgrade);
            CreateActionButton(win.transform, "BuyAmmo", "Buy Rifle Ammo (x12 Rounds) — 30g", font, new Vector2(0.52f, 0.355f), new Vector2(0.97f, 0.43f), new Color(0.52f, 0.38f, 0.18f), () => BuySupply(ItemId.RifleAmmo, 30, "Rifle Ammo", 12));
            CreateActionButton(win.transform, "BuyBarrel", "Buy Weapon Barrel — 75g", font, new Vector2(0.52f, 0.265f), new Vector2(0.74f, 0.34f), new Color(0.36f, 0.38f, 0.48f), () => BuySupply(ItemId.WeaponBarrel, 75, "Weapon Barrel", 1));
            CreateActionButton(win.transform, "BuyTrigger", "Buy Trigger Part — 65g", font, new Vector2(0.75f, 0.265f), new Vector2(0.97f, 0.34f), new Color(0.36f, 0.38f, 0.48f), () => BuySupply(ItemId.TriggerAssembly, 65, "Trigger Assembly", 1));
            CreateActionButton(win.transform, "BuyMedkit", "Buy Medkit (+45 HP [H]) — 35g", font, new Vector2(0.52f, 0.165f), new Vector2(0.97f, 0.24f), new Color(0.24f, 0.48f, 0.40f), () => BuySupply(ItemId.Medkit, 35, "Field Medkit", 1));
            CreateActionButton(win.transform, "BuyFood", "Buy Cooked Ration Fish (+32 HP [K]) — 22g", font, new Vector2(0.52f, 0.065f), new Vector2(0.97f, 0.145f), new Color(0.36f, 0.42f, 0.24f), () => BuySupply(ItemId.CookedFish, 22, "Cooked Fish", 1));

            backdrop.SetActive(false);
            uiBuilt = true;
        }

        private void CreateSellRow(Transform parent, string name, string label, ItemId item, int priceEach, Font font, float yMin, float height = 0.075f)
        {
            CreateActionButton(parent, name, label, font, new Vector2(0.03f, yMin), new Vector2(0.48f, yMin + height), new Color(0.22f, 0.28f, 0.35f), () =>
            {
                InventorySystem inv = activeInteractor != null ? activeInteractor.Inventory : FindAnyObjectByType<InventorySystem>();
                if (inv == null) return;
                if (item == ItemId.IronOre)
                {
                    int iron = inv.GetCount(ItemId.IronOre);
                    int cobalt = inv.GetCount(ItemId.CobaltOre);
                    if (iron <= 0 && cobalt <= 0)
                    {
                        statusText.text = "No Ore to sell! Mine Iron/Cobalt inside Iron Ridge Mine.";
                        ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.35f);
                        return;
                    }
                    int earned = iron * 18 + cobalt * 26;
                    if (iron > 0) inv.RemoveItemAmount(ItemId.IronOre, iron);
                    if (cobalt > 0) inv.RemoveItemAmount(ItemId.CobaltOre, cobalt);
                    inv.AddItemAmount(ItemId.Coin, earned);
                    statusText.text = $"Sold Ore for +{earned} Gold Coins!";
                    ProceduralSfx.PlayAtPoint("coin", Vector3.zero, 0.65f);
                    VoiceAndEffortAudio.PlayNpcTradeSuccess(Vector3.zero);
                    RefreshUi();
                    return;
                }
                if (item == ItemId.IronIngot)
                {
                    int ingots = inv.GetCount(ItemId.IronIngot);
                    int gems = inv.GetCount(ItemId.Emerald);
                    if (ingots <= 0 && gems <= 0)
                    {
                        statusText.text = "No Ingots or Emeralds to sell yet!";
                        ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.35f);
                        return;
                    }
                    int earned = ingots * 42 + gems * 38;
                    if (ingots > 0) inv.RemoveItemAmount(ItemId.IronIngot, ingots);
                    if (gems > 0) inv.RemoveItemAmount(ItemId.Emerald, gems);
                    inv.AddItemAmount(ItemId.Coin, earned);
                    statusText.text = $"Sold Ingots/Emeralds for +{earned} Gold Coins!";
                    ProceduralSfx.PlayAtPoint("coin", Vector3.zero, 0.65f);
                    VoiceAndEffortAudio.PlayNpcTradeSuccess(Vector3.zero);
                    RefreshUi();
                    return;
                }
                if (item == ItemId.Mango)
                {
                    int mangoes = inv.GetCount(ItemId.Mango);
                    int eggs = inv.GetCount(ItemId.Egg);
                    if (mangoes <= 0 && eggs <= 0)
                    {
                        statusText.text = "No Mangoes or Eggs to sell yet!";
                        ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.35f);
                        return;
                    }
                    int earned = mangoes * 12 + eggs * 10;
                    if (mangoes > 0) inv.RemoveItemAmount(ItemId.Mango, mangoes);
                    if (eggs > 0) inv.RemoveItemAmount(ItemId.Egg, eggs);
                    inv.AddItemAmount(ItemId.Coin, earned);
                    statusText.text = $"Sold Mangoes/Eggs for +{earned} Gold Coins!";
                    ProceduralSfx.PlayAtPoint("coin", Vector3.zero, 0.65f);
                    VoiceAndEffortAudio.PlayNpcTradeSuccess(Vector3.zero);
                    RefreshUi();
                    return;
                }
                if (item == ItemId.RawMeat)
                {
                    int raw = inv.GetCount(ItemId.RawMeat);
                    int cooked = inv.GetCount(ItemId.CookedMeat);
                    if (raw <= 0 && cooked <= 0)
                    {
                        statusText.text = "You don't have any Meat to sell. Hunt Wildlife on the North-West Island!";
                        ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.35f);
                        return;
                    }
                    int earned = raw * 20 + cooked * 38;
                    if (raw > 0) inv.RemoveItemAmount(ItemId.RawMeat, raw);
                    if (cooked > 0) inv.RemoveItemAmount(ItemId.CookedMeat, cooked);
                    inv.AddItemAmount(ItemId.Coin, earned);
                    statusText.text = $"Sold Meat for +{earned} Gold Coins!";
                    ProceduralSfx.PlayAtPoint("coin", Vector3.zero, 0.65f);
                    VoiceAndEffortAudio.PlayNpcTradeSuccess(Vector3.zero);
                    RefreshUi();
                    return;
                }

                int count = inv.GetCount(item);
                if (count <= 0)
                {
                    statusText.text = $"You have 0 {CollectibleItem.FormatItemName(item)} to sell.";
                    ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.35f);
                    return;
                }

                inv.RemoveItemAmount(item, count);
                int gold = count * priceEach;
                inv.AddItemAmount(ItemId.Coin, gold);
                statusText.text = $"Sold {count}x {CollectibleItem.FormatItemName(item)} for +{gold} Gold Coins!";
                ProceduralSfx.PlayAtPoint("coin", Vector3.zero, 0.65f);
                VoiceAndEffortAudio.PlayNpcTradeSuccess(Vector3.zero);
                RefreshUi();
            });
        }

        private void SellAllTradeLoot()
        {
            InventorySystem inv = activeInteractor != null ? activeInteractor.Inventory : FindAnyObjectByType<InventorySystem>();
            if (inv == null) return;

            int total = 0;
            total += SellAllOf(inv, ItemId.RawFish, 15);
            total += SellAllOf(inv, ItemId.CookedFish, 28);
            total += SellAllOf(inv, ItemId.IronOre, 18);
            total += SellAllOf(inv, ItemId.CobaltOre, 26);
            total += SellAllOf(inv, ItemId.Emerald, 38);
            total += SellAllOf(inv, ItemId.IronIngot, 42);
            total += SellAllOf(inv, ItemId.RawMeat, 20);
            total += SellAllOf(inv, ItemId.CookedMeat, 38);
            total += SellAllOf(inv, ItemId.LeatherPelt, 34);
            total += SellAllOf(inv, ItemId.Mango, 12);
            total += SellAllOf(inv, ItemId.Egg, 10);
            total += SellAllOf(inv, ItemId.ScrapMetal, 10);

            if (total <= 0)
            {
                statusText.text = "No trade loot to sell yet! Catch fish, smelt iron ingots, or hunt wild boars.";
                ProceduralSfx.PlayAtPoint("minigame_fail", Vector3.zero, 0.35f);
                return;
            }

            inv.AddItemAmount(ItemId.Coin, total);
            statusText.text = $"Sold all trade loot for +{total} Gold Coins!";
            ProceduralSfx.PlayAtPoint("coin", Vector3.zero, 0.8f);
            VoiceAndEffortAudio.PlayNpcTradeSuccess(Vector3.zero);
            RefreshUi();
        }

        private static int SellAllOf(InventorySystem inv, ItemId id, int price)
        {
            int c = inv.GetCount(id);
            if (c <= 0) return 0;
            inv.RemoveItemAmount(id, c);
            return c * price;
        }

        private void BuySwordUpgrade()
        {
            if (swordUpgraded) { statusText.text = "Forged Steel Sword already equipped!"; return; }
            InventorySystem inv = activeInteractor != null ? activeInteractor.Inventory : FindAnyObjectByType<InventorySystem>();
            if (inv == null || !inv.HasItem(ItemId.Coin, 110))
            {
                statusText.text = "Need 110 Gold Coins for the Forged Steel Sword!";
                VoiceAndEffortAudio.PlayNpcCantAfford(Vector3.zero);
                return;
            }

            inv.RemoveItemAmount(ItemId.Coin, 110);
            swordUpgraded = true;
            SurvivalSwordController sword = FindAnyObjectByType<SurvivalSwordController>();
            sword?.UpgradeBlade(1.45f);
            VoiceAndEffortAudio.PlayNpcTradeSuccess(Vector3.zero);
            statusText.text = "Upgraded! Forged Steel Sword (+45% Slash & Power Thrust damage)!";
            RefreshUi();
        }

        private void BuyBoatUpgrade()
        {
            if (boatUpgraded) { statusText.text = "Twin-Hull Boat Motor already installed!"; return; }
            InventorySystem inv = activeInteractor != null ? activeInteractor.Inventory : FindAnyObjectByType<InventorySystem>();
            if (inv == null || !inv.HasItem(ItemId.Coin, 95))
            {
                statusText.text = "Need 95 Gold Coins for the Twin-Hull Boat Motor!";
                VoiceAndEffortAudio.PlayNpcCantAfford(Vector3.zero);
                return;
            }

            inv.RemoveItemAmount(ItemId.Coin, 95);
            boatUpgraded = true;
            IslandBoatController boat = FindAnyObjectByType<IslandBoatController>();
            boat?.UpgradeMotor(1.40f);
            VoiceAndEffortAudio.PlayNpcTradeSuccess(Vector3.zero);
            statusText.text = "Upgraded! Boat cruises +40% faster across the Archipelago!";
            RefreshUi();
        }

        private void BuyVestUpgrade()
        {
            if (vestUpgraded) { statusText.text = "Reinforced Armor Vest already equipped!"; return; }
            InventorySystem inv = activeInteractor != null ? activeInteractor.Inventory : FindAnyObjectByType<InventorySystem>();
            if (inv == null || !inv.HasItem(ItemId.Coin, 100))
            {
                statusText.text = "Need 100 Gold Coins for the Reinforced Armor Vest!";
                VoiceAndEffortAudio.PlayNpcCantAfford(Vector3.zero);
                return;
            }

            inv.RemoveItemAmount(ItemId.Coin, 100);
            vestUpgraded = true;
            PlayerHealth hp = FindAnyObjectByType<PlayerHealth>();
            hp?.UpgradeMaxHealth(40f);
            VoiceAndEffortAudio.PlayNpcTradeSuccess(Vector3.zero);
            statusText.text = "Equipped Reinforced Armor Vest (+40 Max HP & Full Heal)!";
            RefreshUi();
        }

        private void BuySupply(ItemId item, int cost, string label, int amount = 1)
        {
            InventorySystem inv = activeInteractor != null ? activeInteractor.Inventory : FindAnyObjectByType<InventorySystem>();
            if (inv == null || !inv.HasItem(ItemId.Coin, cost))
            {
                statusText.text = $"Need {cost} Gold Coins to buy {label}!";
                VoiceAndEffortAudio.PlayNpcCantAfford(Vector3.zero);
                return;
            }

            inv.RemoveItemAmount(ItemId.Coin, cost);
            inv.AddItemAmount(item, Mathf.Max(1, amount));
            statusText.text = $"Purchased +{Mathf.Max(1, amount)} {label}!";
            ProceduralSfx.PlayAtPoint("pickup", Vector3.zero, 0.65f);
            VoiceAndEffortAudio.PlayNpcTradeSuccess(Vector3.zero);
            RefreshUi();
        }

        private void RefreshUi()
        {
            InventorySystem inv = activeInteractor != null ? activeInteractor.Inventory : FindAnyObjectByType<InventorySystem>();
            int coins = inv != null ? inv.GetCount(ItemId.Coin) : 0;
            if (coinsText != null) coinsText.text = $"Gold Coins: {coins}g";

            if (swordUpgradeBtn != null)
            {
                swordUpgradeBtn.interactable = !swordUpgraded;
                Text t = swordUpgradeBtn.GetComponentInChildren<Text>();
                if (t != null) t.text = swordUpgraded ? "Forged Steel Sword — OWNED" : "Forged Steel Sword (+45% Dmg) — 110g";
            }

            if (boatUpgradeBtn != null)
            {
                boatUpgradeBtn.interactable = !boatUpgraded;
                Text t = boatUpgradeBtn.GetComponentInChildren<Text>();
                if (t != null) t.text = boatUpgraded ? "Twin-Hull Boat Motor — INSTALLED" : "Twin-Hull Boat Motor (+40% Speed) — 95g";
            }

            if (vestUpgradeBtn != null)
            {
                vestUpgradeBtn.interactable = !vestUpgraded;
                Text t = vestUpgradeBtn.GetComponentInChildren<Text>();
                if (t != null) t.text = vestUpgraded ? "Reinforced Armor Vest — EQUIPPED" : "Reinforced Armor Vest (+40 Max HP) — 100g";
            }
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static Text CreateText(Transform parent, string name, string body, Font font, int size, FontStyle style, Color color, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Text txt = go.AddComponent<Text>();
            txt.text = body;
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleLeft;
            return txt;
        }

        private static Button CreateActionButton(Transform parent, string name, string label, Font font, Vector2 min, Vector2 max, Color bgColor, Action onClick)
        {
            GameObject go = CreatePanel(parent, name, min, max, bgColor);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            Text txt = CreateText(go.transform, "Label", label, font, 16, FontStyle.Bold, Color.white, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));
            txt.alignment = TextAnchor.MiddleCenter;
            return btn;
        }
    }
}
