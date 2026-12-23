using System.IO;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.Gameplay;
using ArcaneTowers.Systems;
using ArcaneTowers.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// Builds Stage 4 (4 UnitData SOs, 4 Unit prefabs in Arcane Steampunk style)
    /// and Stage 5 (2 SpellData SOs, 6 CardData SOs, DefaultDeck, Player/AI EnergySystem & CardDeck,
    /// interactive 4-card HUD in BattleArena.unity).
    /// </summary>
    public static class Stage4And5Builder
    {
        private const string BattleArenaScenePath = "Assets/Scenes/BattleArena.unity";
        private const string SpriteUnlitMaterialPath = "Assets/Art/Materials/SteampunkSpriteUnlit.mat";
        private const string ProjectilePrefabPath = "Assets/Prefabs/Projectiles/AetherBolt.prefab";

        [MenuItem("Arcane Towers/Build Stage 4 & 5 (Units, Energy, Deck, Card UI)")]
        public static void BuildAll()
        {
            EnsureFolders();
            SteampunkArtGenerator.GenerateUnitAndSpellSprites();

            Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteUnlitMaterialPath);
            Projectile boltPrefab = AssetDatabase.LoadAssetAtPath<Projectile>(ProjectilePrefabPath);

            // 1. Create 4 Unit Prefabs
            Unit warriorPrefab = CreateUnitPrefab("Assets/Prefabs/Units/Warrior.prefab", "Warrior", "Unit_Warrior.png", 0.74f, false, spriteMat);
            Unit archerPrefab = CreateUnitPrefab("Assets/Prefabs/Units/Archer.prefab", "Archer", "Unit_Archer.png", 0.68f, false, spriteMat);
            Unit golemPrefab = CreateUnitPrefab("Assets/Prefabs/Units/Golem.prefab", "Golem", "Unit_Golem.png", 0.96f, false, spriteMat);
            Unit dronePrefab = CreateUnitPrefab("Assets/Prefabs/Units/Drone.prefab", "Drone", "Unit_Drone.png", 0.70f, true, spriteMat);

            // 2. Create 4 UnitData ScriptableObjects (Starter designer balance parameters)
            UnitData warriorData = CreateOrUpdateUnitData("Assets/ScriptableObjects/Units/Unit_Warrior.asset",
                "warrior", "Воїн", warriorPrefab, "Unit_Warrior.png",
                600f, 1.55f, 85f, 0.75f, 3.2f, 1.0f,
                UnitDomain.Ground, TargetTypeMask.GroundAndBuilding, null, 0.74f, 0.26f);

            UnitData archerData = CreateOrUpdateUnitData("Assets/ScriptableObjects/Units/Unit_Archer.asset",
                "archer", "Лучник", archerPrefab, "Unit_Archer.png",
                320f, 1.45f, 65f, 3.1f, 4.2f, 0.85f,
                UnitDomain.Ground, TargetTypeMask.All, boltPrefab, 0.68f, 0.24f);

            UnitData golemData = CreateOrUpdateUnitData("Assets/ScriptableObjects/Units/Unit_Golem.asset",
                "golem", "Голем", golemPrefab, "Unit_Golem.png",
                1500f, 0.95f, 165f, 0.95f, 6.0f, 1.6f,
                UnitDomain.Ground, TargetTypeMask.Building, null, 0.96f, 0.38f);

            UnitData droneData = CreateOrUpdateUnitData("Assets/ScriptableObjects/Units/Unit_Drone.asset",
                "drone", "Дрон", dronePrefab, "Unit_Drone.png",
                260f, 2.1f, 75f, 2.3f, 4.0f, 0.9f,
                UnitDomain.Air, TargetTypeMask.All, boltPrefab, 0.70f, 0.24f);

            // 3. Create 2 SpellData ScriptableObjects
            SpellData fireballData = CreateOrUpdateSpellData("Assets/ScriptableObjects/Spells/Spell_Fireball.asset",
                "fireball", "Вогняна куля", "Icon_Fireball.png",
                SpellEffectType.DamageEnemies, 2.1f, 260f, true, new Color(1f, 0.45f, 0.15f, 1f));

            SpellData healData = CreateOrUpdateSpellData("Assets/ScriptableObjects/Spells/Spell_Heal.asset",
                "heal", "Лікування", "Icon_Heal.png",
                SpellEffectType.HealAllies, 2.3f, 280f, false, new Color(0.35f, 0.95f, 0.72f, 1f));

            // 4. Create 6 CardData ScriptableObjects
            CardData cardWarrior = CreateOrUpdateCardData("Assets/ScriptableObjects/Cards/Card_Warrior.asset",
                "card_warrior", "Воїн", "Ближній бій, наземні цілі.", CardType.Unit, 3, "Unit_Warrior.png", warriorData, null);
            CardData cardArcher = CreateOrUpdateCardData("Assets/ScriptableObjects/Cards/Card_Archer.asset",
                "card_archer", "Лучник", "Дистанційна атака, земля й повітря.", CardType.Unit, 3, "Unit_Archer.png", archerData, null);
            CardData cardGolem = CreateOrUpdateCardData("Assets/ScriptableObjects/Cards/Card_Golem.asset",
                "card_golem", "Голем", "Багато HP, атакує лише будівлі.", CardType.Unit, 5, "Unit_Golem.png", golemData, null);
            CardData cardDrone = CreateOrUpdateCardData("Assets/ScriptableObjects/Cards/Card_Drone.asset",
                "card_drone", "Дрон", "Літає, поза досяжністю Воїна й Голема.", CardType.Unit, 4, "Unit_Drone.png", droneData, null);
            CardData cardFireball = CreateOrUpdateCardData("Assets/ScriptableObjects/Cards/Card_Fireball.asset",
                "card_fireball", "Вогн. куля", "Шкода по області ворогам.", CardType.Spell, 4, "Icon_Fireball.png", null, fireballData);
            CardData cardHeal = CreateOrUpdateCardData("Assets/ScriptableObjects/Cards/Card_Heal.asset",
                "card_heal", "Лікування", "Відновлення HP союзникам у зоні.", CardType.Spell, 3, "Icon_Heal.png", null, healData);

            // 5. Create DefaultDeck (6 cards)
            DeckConfig defaultDeck = CreateOrUpdateDeckConfig("Assets/ScriptableObjects/Cards/DefaultDeck.asset",
                new[] { cardWarrior, cardArcher, cardGolem, cardDrone, cardFireball, cardHeal });

            // 6. Wire Player/AI EnergySystem, CardDeck, and interactive 4-card HUD in BattleArena.unity
            WireBattleArenaScene(defaultDeck);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArcaneTowers] Stage 4 & 5 build completed successfully.");
        }

        public static void BuildAllAndCaptureScreenshot()
        {
            BuildAll();

            string screenshotDir = Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
                ".gemini", "antigravity", "brain", "7973ae6b-9d1a-4b96-a68c-4b7936c0a8f1");
            Directory.CreateDirectory(screenshotDir);

            CaptureStage4And5Preview(Path.Combine(screenshotDir, "stage4_5_battle_arena.png"));
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/Prefabs/Units",
                "Assets/ScriptableObjects/Units",
                "Assets/ScriptableObjects/Spells",
                "Assets/ScriptableObjects/Cards"
            };
            foreach (string f in folders)
            {
                if (!Directory.Exists(f)) Directory.CreateDirectory(f);
            }
        }

        private static Unit CreateUnitPrefab(
            string path, string name, string bodySpriteFile, float scale, bool isAir, Material spriteMat)
        {
            GameObject root = new GameObject(name);

            Health health = root.AddComponent<Health>();
            UnitMovement movement = root.AddComponent<UnitMovement>();
            UnitCombat combat = root.AddComponent<UnitCombat>();
            Unit unit = root.AddComponent<Unit>();

            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.radius = scale * 0.4f;
            col.isTrigger = true;

            int baseSort = isAir ? 22 : 16;

            // Shadow
            GameObject shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(root.transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, isAir ? -0.45f : -0.22f, 0f);
            shadowGo.transform.localScale = new Vector3(scale * 0.85f, scale * 0.55f, 1f);
            SpriteRenderer shadowSr = shadowGo.AddComponent<SpriteRenderer>();
            shadowSr.sprite = SteampunkArtGenerator.LoadSprite("UnitShadow.png");
            shadowSr.sharedMaterial = spriteMat;
            shadowSr.sortingOrder = baseSort - 2;

            // VisualRoot (animated bob/hover/attack pulse)
            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);
            visualRoot.transform.localPosition = new Vector3(0f, isAir ? 0.16f : 0f, 0f);

            // Team ring accent underneath body
            GameObject accentGo = new GameObject("TeamAccent");
            accentGo.transform.SetParent(visualRoot.transform, false);
            accentGo.transform.localScale = Vector3.one * (scale * 0.95f);
            SpriteRenderer accentSr = accentGo.AddComponent<SpriteRenderer>();
            accentSr.sprite = SteampunkArtGenerator.LoadSprite("TeamRing.png");
            accentSr.sharedMaterial = spriteMat;
            accentSr.color = SteampunkArtGenerator.PlayerAether;
            accentSr.sortingOrder = baseSort - 1;

            // Main steampunk unit sprite
            GameObject bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(visualRoot.transform, false);
            bodyGo.transform.localScale = Vector3.one * scale;
            SpriteRenderer bodySr = bodyGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = SteampunkArtGenerator.LoadSprite(bodySpriteFile);
            bodySr.sharedMaterial = spriteMat;
            bodySr.sortingOrder = baseSort;

            // Compact WorldHealthBar
            WorldHealthBar hpBar = CreateUnitHealthBar(root.transform, scale * 0.95f, scale * 0.65f + (isAir ? 0.18f : 0.06f), spriteMat);

            SetSerializedField(unit, "health", health);
            SetSerializedField(unit, "movement", movement);
            SetSerializedField(unit, "combat", combat);
            SetSerializedField(unit, "healthBar", hpBar);
            SetSerializedField(unit, "visualRoot", visualRoot.transform);
            SetSerializedField(unit, "bodyRenderer", bodySr);
            SetSerializedField(unit, "teamAccentRenderer", accentSr);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved.GetComponent<Unit>();
        }

        private static WorldHealthBar CreateUnitHealthBar(Transform parent, float width, float yOffset, Material spriteMat)
        {
            GameObject barRoot = new GameObject("HealthBar");
            barRoot.transform.SetParent(parent, false);
            barRoot.transform.localPosition = new Vector3(0f, yOffset, 0f);

            Sprite whiteSprite = SteampunkArtGenerator.LoadSprite("SolidWhite.png");

            GameObject borderGo = new GameObject("Border");
            borderGo.transform.SetParent(barRoot.transform, false);
            SpriteRenderer borderSr = borderGo.AddComponent<SpriteRenderer>();
            borderSr.sprite = whiteSprite;
            borderSr.sharedMaterial = spriteMat;
            borderSr.color = SteampunkArtGenerator.BrassGold;
            borderSr.sortingOrder = 29;
            borderGo.transform.localScale = new Vector3(width + 0.05f, 0.14f, 1f);

            GameObject bgGo = new GameObject("Background");
            bgGo.transform.SetParent(barRoot.transform, false);
            SpriteRenderer bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = whiteSprite;
            bgSr.sharedMaterial = spriteMat;
            bgSr.color = SteampunkArtGenerator.SlateDark;
            bgSr.sortingOrder = 30;
            bgGo.transform.localScale = new Vector3(width, 0.09f, 1f);

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(barRoot.transform, false);
            SpriteRenderer fillSr = fillGo.AddComponent<SpriteRenderer>();
            fillSr.sprite = whiteSprite;
            fillSr.sharedMaterial = spriteMat;
            fillSr.color = SteampunkArtGenerator.PlayerAether;
            fillSr.sortingOrder = 31;
            fillGo.transform.localScale = new Vector3(width, 0.09f, 1f);

            WorldHealthBar bar = barRoot.AddComponent<WorldHealthBar>();
            SetSerializedField(bar, "fillTransform", fillGo.transform);
            SetSerializedField(bar, "fillRenderer", fillSr);
            SetSerializedField(bar, "barRoot", barRoot);
            SetSerializedField(bar, "fullFillWidth", width);
            return bar;
        }

        private static UnitData CreateOrUpdateUnitData(
            string path, string id, string displayName, Unit prefab, string iconFile,
            float hp, float speed, float dmg, float atkRange, float detRange, float cd,
            UnitDomain domain, TargetTypeMask allowedTargets, Projectile boltPrefab,
            float visualScale, float bodyRadius)
        {
            UnitData asset = AssetDatabase.LoadAssetAtPath<UnitData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<UnitData>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.unitId = id;
            asset.displayName = displayName;
            asset.prefab = prefab;
            asset.icon = SteampunkArtGenerator.LoadSprite(iconFile);
            asset.maxHealth = hp;
            asset.moveSpeed = speed;
            asset.damage = dmg;
            asset.attackRange = atkRange;
            asset.detectionRange = detRange;
            asset.attackCooldown = cd;
            asset.domain = domain;
            asset.allowedTargets = allowedTargets;
            asset.projectilePrefab = boltPrefab;
            asset.visualScale = visualScale;
            asset.bodyRadius = bodyRadius;

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static SpellData CreateOrUpdateSpellData(
            string path, string id, string displayName, string iconFile,
            SpellEffectType type, float radius, float value, bool affectsBuildings, Color color)
        {
            SpellData asset = AssetDatabase.LoadAssetAtPath<SpellData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SpellData>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.spellId = id;
            asset.displayName = displayName;
            asset.icon = SteampunkArtGenerator.LoadSprite(iconFile);
            asset.effectType = type;
            asset.radius = radius;
            asset.effectValue = value;
            asset.affectsBuildings = affectsBuildings;
            asset.effectColor = color;

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static CardData CreateOrUpdateCardData(
            string path, string id, string displayName, string desc,
            CardType type, int cost, string iconFile, UnitData unit, SpellData spell)
        {
            CardData asset = AssetDatabase.LoadAssetAtPath<CardData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<CardData>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.cardId = id;
            asset.displayName = displayName;
            asset.description = desc;
            asset.cardType = type;
            asset.energyCost = cost;
            asset.icon = SteampunkArtGenerator.LoadSprite(iconFile);
            asset.unitData = unit;
            asset.spellData = spell;

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static DeckConfig CreateOrUpdateDeckConfig(string path, CardData[] cards)
        {
            DeckConfig asset = AssetDatabase.LoadAssetAtPath<DeckConfig>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DeckConfig>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.cards = cards;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void WireBattleArenaScene(DeckConfig defaultDeck)
        {
            Scene scene = EditorSceneManager.OpenScene(BattleArenaScenePath, OpenSceneMode.Single);

            // Create or replace Systems root
            GameObject oldSystems = GameObject.Find("Systems");
            if (oldSystems != null) Object.DestroyImmediate(oldSystems);

            GameObject systemsRoot = new GameObject("Systems");

            EnergySystem playerEnergy = CreateEnergyObject("PlayerEnergy", systemsRoot.transform, Team.Player);
            EnergySystem aiEnergy = CreateEnergyObject("AIEnergy", systemsRoot.transform, Team.AI);
            CardDeck playerDeck = CreateDeckObject("PlayerDeck", systemsRoot.transform, Team.Player, defaultDeck);
            CreateDeckObject("AIDeck", systemsRoot.transform, Team.AI, defaultDeck);

            // Upgrade BottomBar card slots to interactive CardView components
            GameObject canvasGo = GameObject.Find("BattleHUDCanvas");
            BattleHUDController hud = canvasGo.GetComponent<BattleHUDController>();
            Transform bottomBar = canvasGo.transform.Find("BottomBar");
            Transform energyFill = bottomBar.Find("EnergyBox/EnergyFill");
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            CardView[] cardViews = new CardView[CardDeck.HandSize];
            for (int i = 0; i < CardDeck.HandSize; i++)
            {
                Transform oldSlot = bottomBar.Find($"CardSlot_{i + 1}");
                if (oldSlot != null) Object.DestroyImmediate(oldSlot.gameObject);

                float slotX = -367.5f + i * 245f;
                CardData previewCard = defaultDeck.cards != null && i < defaultDeck.cards.Length ? defaultDeck.cards[i] : null;
                cardViews[i] = CreateCardSlotUI(bottomBar, i, slotX, uiFont, previewCard);
            }

            SetSerializedField(hud, "playerEnergy", playerEnergy);
            SetSerializedField(hud, "playerDeck", playerDeck);
            SetSerializedField(hud, "energyFillRect", energyFill != null ? energyFill.GetComponent<RectTransform>() : null);

            SerializedObject hudSo = new SerializedObject(hud);
            SerializedProperty slotsProp = hudSo.FindProperty("cardSlots");
            slotsProp.arraySize = CardDeck.HandSize;
            for (int i = 0; i < CardDeck.HandSize; i++)
            {
                slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = cardViews[i];
            }
            hudSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hud);

            EditorSceneManager.SaveScene(scene, BattleArenaScenePath);
        }

        private static EnergySystem CreateEnergyObject(string name, Transform parent, Team team)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            EnergySystem energy = go.AddComponent<EnergySystem>();
            SetSerializedField(energy, "ownerTeam", team);
            return energy;
        }

        private static CardDeck CreateDeckObject(string name, Transform parent, Team team, DeckConfig deckConfig)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            CardDeck deck = go.AddComponent<CardDeck>();
            SetSerializedField(deck, "ownerTeam", team);
            SetSerializedField(deck, "deckConfig", deckConfig);
            return deck;
        }

        private static CardView CreateCardSlotUI(Transform parent, int slotIndex, float xPos, Font font, CardData previewCard)
        {
            GameObject slotGo = new GameObject($"CardSlot_{slotIndex + 1}");
            slotGo.transform.SetParent(parent, false);
            RectTransform rt = slotGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(xPos, 42f);
            rt.sizeDelta = new Vector2(220f, 186f);

            Image frameImg = slotGo.AddComponent<Image>();
            frameImg.sprite = SteampunkArtGenerator.LoadSprite("UI_CardFrame.png");
            frameImg.type = Image.Type.Sliced;
            frameImg.color = Color.white;

            Button btn = slotGo.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.disabledColor = new Color(0.65f, 0.65f, 0.65f, 1f);
            btn.colors = cb;

            // Icon
            GameObject iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(slotGo.transform, false);
            RectTransform iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(0f, 18f);
            iconRt.sizeDelta = new Vector2(104f, 104f);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.sprite = previewCard != null ? previewCard.icon : null;

            // Card Name
            GameObject nameGo = new GameObject("CardName");
            nameGo.transform.SetParent(slotGo.transform, false);
            RectTransform nameRt = nameGo.AddComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0.5f, 0f);
            nameRt.anchorMax = new Vector2(0.5f, 0f);
            nameRt.anchoredPosition = new Vector2(0f, 26f);
            nameRt.sizeDelta = new Vector2(200f, 38f);
            Text nameText = nameGo.AddComponent<Text>();
            nameText.font = font;
            nameText.fontSize = 26;
            nameText.fontStyle = FontStyle.Bold;
            nameText.color = SteampunkArtGenerator.BrassGold;
            nameText.alignment = TextAnchor.MiddleCenter;
            nameText.text = previewCard != null ? previewCard.displayName : $"Слот {slotIndex + 1}";

            // Cost Badge (top-right corner)
            GameObject badgeGo = new GameObject("CostBadge");
            badgeGo.transform.SetParent(slotGo.transform, false);
            RectTransform badgeRt = badgeGo.AddComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(1f, 1f);
            badgeRt.anchorMax = new Vector2(1f, 1f);
            badgeRt.anchoredPosition = new Vector2(-26f, -26f);
            badgeRt.sizeDelta = new Vector2(54f, 54f);
            Image badgeImg = badgeGo.AddComponent<Image>();
            badgeImg.sprite = SteampunkArtGenerator.LoadSprite("UI_CostBadge.png");

            GameObject costTextGo = new GameObject("CostText");
            costTextGo.transform.SetParent(badgeGo.transform, false);
            RectTransform costRt = costTextGo.AddComponent<RectTransform>();
            costRt.anchorMin = Vector2.zero;
            costRt.anchorMax = Vector2.one;
            costRt.offsetMin = Vector2.zero;
            costRt.offsetMax = Vector2.zero;
            Text costText = costTextGo.AddComponent<Text>();
            costText.font = font;
            costText.fontSize = 28;
            costText.fontStyle = FontStyle.Bold;
            costText.color = Color.white;
            costText.alignment = TextAnchor.MiddleCenter;
            costText.text = previewCard != null ? previewCard.energyCost.ToString() : "0";

            // Disabled Overlay (dimmed when energy < cost)
            GameObject disabledGo = new GameObject("DisabledOverlay");
            disabledGo.transform.SetParent(slotGo.transform, false);
            RectTransform disRt = disabledGo.AddComponent<RectTransform>();
            disRt.anchorMin = Vector2.zero;
            disRt.anchorMax = Vector2.one;
            disRt.offsetMin = new Vector2(6f, 6f);
            disRt.offsetMax = new Vector2(-6f, -6f);
            Image disImg = disabledGo.AddComponent<Image>();
            disImg.color = new Color(0.05f, 0.06f, 0.10f, 0.55f);
            disImg.raycastTarget = false;
            disImg.enabled = false;

            // Selection Highlight Border
            GameObject selGo = new GameObject("SelectionHighlight");
            selGo.transform.SetParent(slotGo.transform, false);
            RectTransform selRt = selGo.AddComponent<RectTransform>();
            selRt.anchorMin = Vector2.zero;
            selRt.anchorMax = Vector2.one;
            selRt.offsetMin = Vector2.zero;
            selRt.offsetMax = Vector2.zero;
            Image selImg = selGo.AddComponent<Image>();
            selImg.sprite = SteampunkArtGenerator.LoadSprite("UI_CardSelectGlow.png");
            selImg.type = Image.Type.Sliced;
            selImg.raycastTarget = false;
            selGo.SetActive(false);

            CardView view = slotGo.AddComponent<CardView>();
            SetSerializedField(view, "slotIndex", slotIndex);
            SetSerializedField(view, "button", btn);
            SetSerializedField(view, "iconImage", iconImg);
            SetSerializedField(view, "nameText", nameText);
            SetSerializedField(view, "costText", costText);
            SetSerializedField(view, "selectionHighlight", selGo);
            SetSerializedField(view, "disabledOverlay", disImg);
            return view;
        }

        private static void CaptureStage4And5Preview(string outputPngPath)
        {
            EditorSceneManager.OpenScene(BattleArenaScenePath, OpenSceneMode.Single);
            Camera cam = Camera.main;

            // Spawn temporary non-saved showcase instances of all 4 unit types so screenshot shows them on the lanes!
            GameObject showcaseRoot = new GameObject("_TempUnitShowcase");
            SpawnPreviewUnit("Assets/Prefabs/Units/Warrior.prefab", showcaseRoot.transform, new Vector3(-3.1f, -1.6f, 0f), SteampunkArtGenerator.PlayerAether);
            SpawnPreviewUnit("Assets/Prefabs/Units/Archer.prefab", showcaseRoot.transform, new Vector3(-2.3f, -2.1f, 0f), SteampunkArtGenerator.PlayerAether);
            SpawnPreviewUnit("Assets/Prefabs/Units/Golem.prefab", showcaseRoot.transform, new Vector3(3.1f, -1.4f, 0f), SteampunkArtGenerator.PlayerAether);
            SpawnPreviewUnit("Assets/Prefabs/Units/Drone.prefab", showcaseRoot.transform, new Vector3(2.2f, -0.4f, 0f), SteampunkArtGenerator.PlayerAether);

            SpawnPreviewUnit("Assets/Prefabs/Units/Warrior.prefab", showcaseRoot.transform, new Vector3(-3.1f, 1.5f, 0f), SteampunkArtGenerator.AiCrimson);
            SpawnPreviewUnit("Assets/Prefabs/Units/Drone.prefab", showcaseRoot.transform, new Vector3(3.1f, 1.6f, 0f), SteampunkArtGenerator.AiCrimson);

            Canvas[] canvases = Object.FindObjectsByType<Canvas>();
            RenderMode[] prevModes = new RenderMode[canvases.Length];
            for (int i = 0; i < canvases.Length; i++)
            {
                prevModes[i] = canvases[i].renderMode;
                canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                canvases[i].worldCamera = cam;
                canvases[i].planeDistance = 5f;
            }
            Canvas.ForceUpdateCanvases();

            RenderTexture rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            // Warm-up render pass so URP 2D Sprite-Unlit-Default renders at full brightness in batchmode
            cam.Render();
            cam.Render();

            RenderTexture prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            tex.Apply();

            cam.targetTexture = null;
            RenderTexture.active = prevActive;
            Object.DestroyImmediate(rt);

            File.WriteAllBytes(outputPngPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            Object.DestroyImmediate(showcaseRoot);
            for (int i = 0; i < canvases.Length; i++)
            {
                canvases[i].renderMode = prevModes[i];
            }

            Debug.Log($"[ArcaneTowers] Captured Stage 4 & 5 preview screenshot: {outputPngPath}");
        }

        private static void SpawnPreviewUnit(string prefabPath, Transform parent, Vector3 pos, Color teamColor)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = pos;
            Transform accent = inst.transform.Find("VisualRoot/TeamAccent");
            if (accent != null) accent.GetComponent<SpriteRenderer>().color = teamColor;
            Transform fill = inst.transform.Find("HealthBar/Fill");
            if (fill != null) fill.GetComponent<SpriteRenderer>().color = teamColor;
        }

        private static void SetSerializedField(Object target, string fieldName, object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogWarning($"[ArcaneTowers] SerializedProperty '{fieldName}' not found on {target.GetType().Name}");
                return;
            }

            switch (value)
            {
                case float f: prop.floatValue = f; break;
                case int i: prop.intValue = i; break;
                case string s: prop.stringValue = s; break;
                case bool b: prop.boolValue = b; break;
                case System.Enum e: prop.intValue = System.Convert.ToInt32(e); break;
                case Object obj: prop.objectReferenceValue = obj; break;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }
}
