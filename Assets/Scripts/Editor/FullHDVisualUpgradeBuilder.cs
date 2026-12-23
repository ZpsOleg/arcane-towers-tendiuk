using System.IO;
using System.Linq;
using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.Gameplay;
using ArcaneTowers.Systems;
using ArcaneTowers.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// Upgrades the entire project to native Full HD (1920x1080, 16:9) with:
    /// - Illustrated Arcane Steampunk MainMenu (full-bleed Key Art, left menu column, How To Play modal, Music/SFX toggles)
    /// - Illustrated 2.5D BattleArena (left 70% painted Steampunk map + 6 illustrated buildings + numeric HP bars + illustrated unit tokens)
    /// - Ornate right 30% Side Panel HUD (Timer, 10-segment Energy Bar, 2x2 full-art Cards with hotkeys 1-4, "ДАЛІ" queue preview)
    /// </summary>
    public static class FullHDVisualUpgradeBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string BattleArenaScenePath = "Assets/Scenes/BattleArena.unity";
        private const string SpriteUnlitMaterialPath = "Assets/Art/Materials/SteampunkSpriteUnlit.mat";

        [MenuItem("Arcane Towers/Build Full HD 1920x1080 Illustrated Edition")]
        public static void BuildAll()
        {
            ConfigureFullHDPlayerSettings();
            IllustratedArtProcessor.ProcessAllIllustratedArt();

            Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteUnlitMaterialPath);
            UpdateScriptableObjectIcons();
            UpdateUnitPrefabs(spriteMat);

            BuildFullHDMainMenu();
            BuildFullHDBattleArena(spriteMat);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(BattleArenaScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArcaneTowers] Full HD 1920x1080 Illustrated Edition built successfully.");
        }

        public static void BuildAllAndCaptureScreenshots()
        {
            BuildAll();

            string screenshotDir = Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
                ".gemini", "antigravity", "brain", "7973ae6b-9d1a-4b96-a68c-4b7936c0a8f1");
            Directory.CreateDirectory(screenshotDir);

            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            RenderFullHDScreenshot(Path.Combine(screenshotDir, "fullhd_main_menu.png"));

            CaptureBattlePreview(Path.Combine(screenshotDir, "fullhd_battle_arena.png"));
        }

        private static void ConfigureFullHDPlayerSettings()
        {
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        }

        private static void UpdateScriptableObjectIcons()
        {
            SetCardAndPayloadIcon("Assets/ScriptableObjects/Cards/Card_Warrior.asset", "CardArt_Warrior.png");
            SetCardAndPayloadIcon("Assets/ScriptableObjects/Cards/Card_Archer.asset", "CardArt_Archer.png");
            SetCardAndPayloadIcon("Assets/ScriptableObjects/Cards/Card_Golem.asset", "CardArt_Golem.png");
            SetCardAndPayloadIcon("Assets/ScriptableObjects/Cards/Card_Drone.asset", "CardArt_Drone.png");
            SetCardAndPayloadIcon("Assets/ScriptableObjects/Cards/Card_Fireball.asset", "CardArt_Fireball.png");
            SetCardAndPayloadIcon("Assets/ScriptableObjects/Cards/Card_Heal.asset", "CardArt_Heal.png");
        }

        private static void SetCardAndPayloadIcon(string cardAssetPath, string illustratedFile)
        {
            CardData card = AssetDatabase.LoadAssetAtPath<CardData>(cardAssetPath);
            Sprite art = IllustratedArtProcessor.Load(illustratedFile);
            if (card == null || art == null) return;

            card.icon = art;
            EditorUtility.SetDirty(card);

            if (card.unitData != null)
            {
                card.unitData.icon = art;
                EditorUtility.SetDirty(card.unitData);
            }

            if (card.spellData != null)
            {
                card.spellData.icon = art;
                EditorUtility.SetDirty(card.spellData);
            }
        }

        private static void UpdateUnitPrefabs(Material spriteMat)
        {
            ApplyTokenToUnitPrefab("Assets/Prefabs/Units/Warrior.prefab", "UnitToken_Warrior.png", 0.92f, false, spriteMat);
            ApplyTokenToUnitPrefab("Assets/Prefabs/Units/Archer.prefab", "UnitToken_Archer.png", 0.86f, false, spriteMat);
            ApplyTokenToUnitPrefab("Assets/Prefabs/Units/Golem.prefab", "UnitToken_Golem.png", 1.12f, false, spriteMat);
            ApplyTokenToUnitPrefab("Assets/Prefabs/Units/Drone.prefab", "UnitToken_Drone.png", 0.90f, true, spriteMat);
        }

        private static void ApplyTokenToUnitPrefab(string prefabPath, string tokenSpriteFile, float scale, bool isDrone, Material spriteMat)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Sprite tokenSprite = IllustratedArtProcessor.Load(tokenSpriteFile);

            Transform body = root.transform.Find("VisualRoot/Body");
            if (body != null && tokenSprite != null)
            {
                body.localScale = Vector3.one * scale;
                SpriteRenderer sr = body.GetComponent<SpriteRenderer>();
                sr.sprite = tokenSprite;
                sr.sharedMaterial = spriteMat;
                sr.color = Color.white;

                // Keep Drone rotors neatly flanking the circular brass token
                if (isDrone)
                {
                    Transform lr = body.Find("LeftRotor");
                    Transform rr = body.Find("RightRotor");
                    if (lr != null) { lr.localPosition = new Vector3(-0.48f, 0.25f, 0f); lr.localScale = Vector3.one * 0.42f; }
                    if (rr != null) { rr.localPosition = new Vector3(0.48f, 0.25f, 0f); rr.localScale = Vector3.one * 0.42f; }
                }
            }

            Transform accent = root.transform.Find("VisualRoot/TeamAccent");
            if (accent != null)
            {
                accent.localScale = Vector3.one * (scale * 1.15f);
            }

            Transform hpBar = root.transform.Find("HealthBar");
            if (hpBar != null)
            {
                hpBar.localPosition = new Vector3(0f, scale * 0.62f + (isDrone ? 0.16f : 0.04f), 0f);
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ==================== FULL HD MAIN MENU (1920x1080) ====================

        private static void BuildFullHDMainMenu()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateMainCamera(new Vector3(0f, 0f, -10f), 5.4f, SteampunkArtGenerator.SlateDeep);
            CreateGlobalLight2D();
            CreateEventSystem();
            CreateAudioManager();

            Canvas canvas = CreateFullHDCanvas("MainMenuCanvas");
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Full-bleed Key Art background
            GameObject bgGo = new GameObject("KeyArtBackground");
            bgGo.transform.SetParent(canvas.transform, false);
            RectTransform bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = IllustratedArtProcessor.Load("MainMenu_KeyArt.png");
            bgImg.preserveAspect = false;

            // Left dark vignette gradient backdrop for ultra-crisp UI readability
            GameObject leftShade = new GameObject("LeftMenuColumn");
            leftShade.transform.SetParent(canvas.transform, false);
            RectTransform lsRt = leftShade.AddComponent<RectTransform>();
            lsRt.anchorMin = new Vector2(0f, 0f);
            lsRt.anchorMax = new Vector2(0f, 1f);
            lsRt.pivot = new Vector2(0f, 0.5f);
            lsRt.anchoredPosition = Vector2.zero;
            lsRt.sizeDelta = new Vector2(720f, 0f);
            Image lsImg = leftShade.AddComponent<Image>();
            lsImg.color = new Color(0.05f, 0.06f, 0.11f, 0.42f);

            // Title block on left (matching image2.png hierarchy)
            CreateText("TitleTop", leftShade.transform, "ARCANE", uiFont, 92, FontStyle.Bold,
                SteampunkArtGenerator.BrassHighlight, new Vector2(360f, 250f), new Vector2(640f, 110f));
            CreateText("TitleBottom", leftShade.transform, "TOWERS", uiFont, 92, FontStyle.Bold,
                SteampunkArtGenerator.BrassGold, new Vector2(360f, 152f), new Vector2(640f, 110f));

            // Ornate brass divider bar
            GameObject div = new GameObject("BrassDivider");
            div.transform.SetParent(leftShade.transform, false);
            RectTransform dRt = div.AddComponent<RectTransform>();
            dRt.anchoredPosition = new Vector2(360f, 82f);
            dRt.sizeDelta = new Vector2(460f, 4f);
            div.AddComponent<Image>().color = SteampunkArtGenerator.BrassGold;

            CreateText("Subtitle", leftShade.transform, "ГОДИННИКОВИЙ ЕФІР  •  ТАКТИЧНА АРЕНА", uiFont, 22, FontStyle.Bold,
                SteampunkArtGenerator.PlayerAetherGlow, new Vector2(360f, 46f), new Vector2(600f, 38f));

            // Primary "ДО БОЮ" button
            Button startBtn = CreateMenuButton("StartBattleButton", leftShade.transform, "ДО БОЮ", uiFont, 36,
                new Vector2(360f, -55f), new Vector2(430f, 84f), "UI_BrassButton_Primary.png", Color.white);

            // Secondary buttons ("Як грати" & "Вийти")
            Button howBtn = CreateMenuButton("HowToPlayButton", leftShade.transform, "Як грати", uiFont, 28,
                new Vector2(360f, -162f), new Vector2(300f, 60f), "UI_BrassButton.png", SteampunkArtGenerator.BrassHighlight);

            Button quitBtn = CreateMenuButton("QuitButton", leftShade.transform, "Вийти", uiFont, 26,
                new Vector2(360f, -242f), new Vector2(260f, 54f), "UI_BrassButton.png", new Color(0.86f, 0.88f, 0.93f, 1f));

            // Bottom-left Music & SFX toggles (matching image2.png)
            Button musicBtn = CreateMenuButton("MusicToggleButton", leftShade.transform, "Музика: УВІМК", uiFont, 20,
                new Vector2(180f, -475f), new Vector2(215f, 46f), "UI_BrassButton.png", SteampunkArtGenerator.BrassHighlight);
            Button sfxBtn = CreateMenuButton("SfxToggleButton", leftShade.transform, "Звуки: УВІМК", uiFont, 20,
                new Vector2(420f, -475f), new Vector2(215f, 46f), "UI_BrassButton.png", SteampunkArtGenerator.BrassHighlight);

            // How To Play modal popup (hidden by default)
            GameObject howPanel = BuildHowToPlayModal(canvas.transform, uiFont, out Button closeHowBtn);

            AddOutlines(canvas.gameObject);

            MainMenuUI menuUi = canvas.gameObject.AddComponent<MainMenuUI>();
            SetSerializedField(menuUi, "battleSceneName", "BattleArena");
            SetSerializedField(menuUi, "startBattleButton", startBtn);
            SetSerializedField(menuUi, "howToPlayButton", howBtn);
            SetSerializedField(menuUi, "quitButton", quitBtn);
            SetSerializedField(menuUi, "howToPlayPanel", howPanel);
            SetSerializedField(menuUi, "closeHowToPlayButton", closeHowBtn);
            SetSerializedField(menuUi, "musicToggleButton", musicBtn);
            SetSerializedField(menuUi, "musicToggleText", musicBtn.GetComponentInChildren<Text>());
            SetSerializedField(menuUi, "sfxToggleButton", sfxBtn);
            SetSerializedField(menuUi, "sfxToggleText", sfxBtn.GetComponentInChildren<Text>());

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static GameObject BuildHowToPlayModal(Transform canvasRoot, Font font, out Button closeBtn)
        {
            GameObject overlay = new GameObject("HowToPlayPanel");
            overlay.transform.SetParent(canvasRoot, false);
            RectTransform ovRt = overlay.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            overlay.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.08f, 0.80f);

            GameObject box = new GameObject("ModalBox");
            box.transform.SetParent(overlay.transform, false);
            RectTransform bRt = box.AddComponent<RectTransform>();
            bRt.sizeDelta = new Vector2(920f, 640f);
            Image bImg = box.AddComponent<Image>();
            bImg.sprite = SteampunkArtGenerator.LoadSprite("UI_BrassPanel.png");
            bImg.type = Image.Type.Sliced;

            CreateText("HowTitle", box.transform, "ЯК ГРАТИ — ARCANE TOWERS", font, 40, FontStyle.Bold,
                SteampunkArtGenerator.BrassGold, new Vector2(0f, 240f), new Vector2(820f, 60f));

            string rules =
                "• Мета: знищ ворожу Реакторну Фортецю (3000 HP) за 4 хвилини.\n" +
                "• Енергія: макс. 10, старт 5 (+1 кожні 2с; в останню хвилину x2).\n" +
                "• Керування: обери карту кліком або клавішами 1–4, скасування — ПКМ / Esc.\n" +
                "• Війська викликаються у двох зонах твоєї нижньої половини арени:\n" +
                "   — Воїн (3): ближній бій по наземних цілях і будівлях.\n" +
                "   — Лучник (3): дальній бій по наземних і повітряних цілях.\n" +
                "   — Голем (5): танк, атакує виключно споруди.\n" +
                "   — Дрон (4): літає; Воїн і Голем не можуть його атакувати.\n" +
                "• Заклинання (Вогняна куля / Лікування) діють у будь-якій точці арени.";

            Text body = CreateText("HowBody", box.transform, rules, font, 24, FontStyle.Normal,
                new Color(0.92f, 0.94f, 0.98f, 1f), new Vector2(0f, 15f), new Vector2(820f, 390f));
            body.alignment = TextAnchor.MiddleLeft;

            closeBtn = CreateMenuButton("CloseHowButton", box.transform, "ЗРОЗУМІЛО", font, 28,
                new Vector2(0f, -240f), new Vector2(300f, 68f), "UI_BrassButton_Primary.png", Color.white);

            overlay.SetActive(false);
            return overlay;
        }

        // ==================== FULL HD BATTLE ARENA (1920x1080) ====================

        private static void BuildFullHDBattleArena(Material spriteMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera shifted right (+3.20) so Arena [-7.48, +7.48] fills exact Left 70% of 1920x1080 screen!
            Camera cam = CreateMainCamera(new Vector3(3.20f, 0f, -10f), 6.0f, SteampunkArtGenerator.SlateDeep);
            CreateGlobalLight2D();
            CreateEventSystem();
            CreateAudioManager();

            // 1. Illustrated Arena Map (Left 70% of screen: width 14.96, height 12.0)
            GameObject arenaRoot = new GameObject("Arena");

            GameObject mapGo = new GameObject("BattleArena_Map");
            mapGo.transform.SetParent(arenaRoot.transform, false);
            SpriteRenderer mapSr = mapGo.AddComponent<SpriteRenderer>();
            mapSr.sprite = IllustratedArtProcessor.Load("BattleArena_Map.png");
            mapSr.sharedMaterial = spriteMat;
            mapSr.sortingOrder = -15;
            if (mapSr.sprite != null)
            {
                Vector2 nativeSize = mapSr.sprite.bounds.size;
                mapGo.transform.localScale = new Vector3(14.96f / nativeSize.x, 12.02f / nativeSize.y, 1f);
            }

            // Two Lanes aligned pixel-perfectly to the painted bridges & roads at X = ±3.76
            GameObject lanesRoot = new GameObject("Lanes");
            lanesRoot.transform.SetParent(arenaRoot.transform, false);
            LaneWaypoints leftLane = CreateLane(lanesRoot.transform, LaneId.Left, -3.76f, spriteMat);
            LaneWaypoints rightLane = CreateLane(lanesRoot.transform, LaneId.Right, 3.76f, spriteMat);

            // 2. 6 Illustrated 2.5D Buildings positioned directly on the painted astrolabe pads!
            GameObject buildingsRoot = new GameObject("Buildings");
            GameObject fortressPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Buildings/MainFortress.prefab");
            GameObject towerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Buildings/DefenseTower.prefab");

            Building playerFortress = PlaceIllustratedBuilding(
                fortressPrefab, buildingsRoot.transform, "Player_MainFortress",
                Team.Player, BuildingType.MainFortress, LaneId.Left, 3000f, 4.6f,
                new Vector3(0f, -3.65f, 0f), "Fortress_Player.png", 1.38f,
                new Vector3(0f, 1.32f, 0f), 2.15f, 0f, spriteMat);

            Building playerLeftTower = PlaceIllustratedBuilding(
                towerPrefab, buildingsRoot.transform, "Player_LeftTower",
                Team.Player, BuildingType.DefenseTower, LaneId.Left, 1500f, 3.55f,
                new Vector3(-3.76f, -3.25f, 0f), "Tower_Player.png", 1.15f,
                new Vector3(-1.95f, -0.05f, 0f), 1.70f, 0.85f, spriteMat);

            Building playerRightTower = PlaceIllustratedBuilding(
                towerPrefab, buildingsRoot.transform, "Player_RightTower",
                Team.Player, BuildingType.DefenseTower, LaneId.Right, 1500f, 3.55f,
                new Vector3(3.76f, -3.25f, 0f), "Tower_Player.png", 1.15f,
                new Vector3(1.95f, -0.05f, 0f), 1.70f, -0.85f, spriteMat);

            Building aiFortress = PlaceIllustratedBuilding(
                fortressPrefab, buildingsRoot.transform, "AI_MainFortress",
                Team.AI, BuildingType.MainFortress, LaneId.Left, 3000f, 4.6f,
                new Vector3(0f, 3.65f, 0f), "Fortress_AI.png", 1.38f,
                new Vector3(0f, -1.32f, 0f), 2.15f, 0f, spriteMat);

            Building aiLeftTower = PlaceIllustratedBuilding(
                towerPrefab, buildingsRoot.transform, "AI_LeftTower",
                Team.AI, BuildingType.DefenseTower, LaneId.Left, 1500f, 3.55f,
                new Vector3(-3.76f, 3.25f, 0f), "Tower_AI.png", 1.15f,
                new Vector3(-1.95f, 0.05f, 0f), 1.70f, 0.85f, spriteMat);

            Building aiRightTower = PlaceIllustratedBuilding(
                towerPrefab, buildingsRoot.transform, "AI_RightTower",
                Team.AI, BuildingType.DefenseTower, LaneId.Right, 1500f, 3.55f,
                new Vector3(3.76f, 3.25f, 0f), "Tower_AI.png", 1.15f,
                new Vector3(1.95f, 0.05f, 0f), 1.70f, -0.85f, spriteMat);

            // 3. Units container & Systems
            GameObject unitsRoot = new GameObject("Units");
            GameObject systemsRoot = new GameObject("Systems");

            DeckConfig defaultDeck = AssetDatabase.LoadAssetAtPath<DeckConfig>("Assets/ScriptableObjects/Cards/DefaultDeck.asset");
            EnergySystem playerEnergy = CreateChild<EnergySystem>(systemsRoot.transform, "PlayerEnergy");
            SetSerializedField(playerEnergy, "ownerTeam", Team.Player);

            EnergySystem aiEnergy = CreateChild<EnergySystem>(systemsRoot.transform, "AIEnergy");
            SetSerializedField(aiEnergy, "ownerTeam", Team.AI);

            CardDeck playerDeck = CreateChild<CardDeck>(systemsRoot.transform, "PlayerDeck");
            SetSerializedField(playerDeck, "ownerTeam", Team.Player);
            SetSerializedField(playerDeck, "deckConfig", defaultDeck);

            CardDeck aiDeck = CreateChild<CardDeck>(systemsRoot.transform, "AIDeck");
            SetSerializedField(aiDeck, "ownerTeam", Team.AI);
            SetSerializedField(aiDeck, "deckConfig", defaultDeck);

            UnitSpawner spawner = CreateChild<UnitSpawner>(systemsRoot.transform, "UnitSpawner");
            SetSerializedField(spawner, "leftLane", leftLane);
            SetSerializedField(spawner, "rightLane", rightLane);
            SetSerializedField(spawner, "unitsContainer", unitsRoot.transform);
            SetSerializedField(spawner, "arenaMinBounds", new Vector2(-7.1f, -5.6f));
            SetSerializedField(spawner, "arenaMaxBounds", new Vector2(7.1f, 5.6f));

            SpellCaster spellCaster = CreateChild<SpellCaster>(systemsRoot.transform, "SpellCaster");
            SetSerializedField(spellCaster, "spellVisualPrefab", LoadPrefabComp<SpellEffectVisual>("Assets/Prefabs/VFX/SpellAreaVFX.prefab"));

            VFXManager vfxMgr = CreateChild<VFXManager>(systemsRoot.transform, "VFXManager");
            SetSerializedField(vfxMgr, "spawnVfxPrefab", LoadPrefabComp<BurstVFX>("Assets/Prefabs/VFX/SpawnVFX.prefab"));
            SetSerializedField(vfxMgr, "hitVfxPrefab", LoadPrefabComp<BurstVFX>("Assets/Prefabs/VFX/HitVFX.prefab"));
            SetSerializedField(vfxMgr, "destroyVfxPrefab", LoadPrefabComp<BurstVFX>("Assets/Prefabs/VFX/DestroyVFX.prefab"));
            SetSerializedField(vfxMgr, "healBurstVfxPrefab", LoadPrefabComp<BurstVFX>("Assets/Prefabs/VFX/HealBurstVFX.prefab"));
            SetSerializedField(vfxMgr, "cameraTransform", cam.transform);

            MatchManager matchManager = CreateChild<MatchManager>(systemsRoot.transform, "MatchManager");
            AIController aiController = CreateChild<AIController>(systemsRoot.transform, "AIController");
            SetSerializedField(aiController, "matchManager", matchManager);
            SetSerializedField(aiController, "aiEnergy", aiEnergy);
            SetSerializedField(aiController, "aiDeck", aiDeck);
            SetSerializedField(aiController, "unitSpawner", spawner);
            SetSerializedField(aiController, "spellCaster", spellCaster);

            // PlacementPreview world circle
            GameObject previewGo = new GameObject("PlacementPreview");
            SpriteRenderer previewSr = previewGo.AddComponent<SpriteRenderer>();
            previewSr.sprite = SteampunkArtGenerator.LoadSprite("SpellAreaRing.png");
            previewSr.sharedMaterial = spriteMat;
            previewSr.sortingOrder = 25;
            previewGo.SetActive(false);

            // 4. Ornate Right Side-Panel HUD Canvas (1920x1080)
            Canvas canvas = CreateFullHDCanvas("BattleHUDCanvas");
            BattleHUDController hud = BuildSidePanelHUD(canvas.transform, defaultDeck, playerFortress, aiFortress,
                playerEnergy, playerDeck, matchManager, out Text feedbackText, out ResultPanel resultPanel);

            // Wire PlayerInputController
            PlayerInputController inputCtrl = CreateChild<PlayerInputController>(systemsRoot.transform, "PlayerInputController");
            SetSerializedField(inputCtrl, "mainCamera", cam);
            SetSerializedField(inputCtrl, "matchManager", matchManager);
            SetSerializedField(inputCtrl, "hudController", hud);
            SetSerializedField(inputCtrl, "playerEnergy", playerEnergy);
            SetSerializedField(inputCtrl, "playerDeck", playerDeck);
            SetSerializedField(inputCtrl, "unitSpawner", spawner);
            SetSerializedField(inputCtrl, "spellCaster", spellCaster);
            SetSerializedField(inputCtrl, "leftZoneRenderer", leftLane.PlayerSpawnZone.GetComponent<SpriteRenderer>());
            SetSerializedField(inputCtrl, "rightZoneRenderer", rightLane.PlayerSpawnZone.GetComponent<SpriteRenderer>());
            SetSerializedField(inputCtrl, "previewRoot", previewGo.transform);
            SetSerializedField(inputCtrl, "previewCircleRenderer", previewSr);
            SetSerializedField(inputCtrl, "feedbackText", feedbackText);
            SetSerializedField(inputCtrl, "idleZoneColor", new Color(0f, 0.78f, 0.94f, 0.06f));
            SetSerializedField(inputCtrl, "activeZoneColor", new Color(0.18f, 0.92f, 1f, 0.68f));

            // Wire MatchManager
            SetSerializedField(matchManager, "playerMainFortress", playerFortress);
            SetSerializedField(matchManager, "playerLeftTower", playerLeftTower);
            SetSerializedField(matchManager, "playerRightTower", playerRightTower);
            SetSerializedField(matchManager, "aiMainFortress", aiFortress);
            SetSerializedField(matchManager, "aiLeftTower", aiLeftTower);
            SetSerializedField(matchManager, "aiRightTower", aiRightTower);
            SetSerializedField(matchManager, "playerEnergy", playerEnergy);
            SetSerializedField(matchManager, "aiEnergy", aiEnergy);
            SetSerializedField(matchManager, "aiController", aiController);
            SetSerializedField(matchManager, "hudController", hud);
            SetSerializedField(matchManager, "resultPanel", resultPanel);

            EditorSceneManager.SaveScene(scene, BattleArenaScenePath);
        }

        private static LaneWaypoints CreateLane(Transform parent, LaneId laneId, float laneX, Material spriteMat)
        {
            string laneName = laneId == LaneId.Left ? "LeftLane" : "RightLane";
            GameObject laneGo = new GameObject(laneName);
            laneGo.transform.SetParent(parent, false);

            BoxCollider2D playerZone = CreateSpawnZone($"{laneName}_PlayerSpawnZone", laneGo.transform,
                new Vector3(laneX, -1.75f, 0f), new Vector2(5.4f, 2.0f),
                new Color(0f, 0.78f, 0.94f, 0.06f), spriteMat);

            BoxCollider2D aiZone = CreateSpawnZone($"{laneName}_AISpawnZone", laneGo.transform,
                new Vector3(laneX, 1.75f, 0f), new Vector2(5.4f, 2.0f),
                new Color(0.90f, 0.22f, 0.27f, 0.02f), spriteMat);

            GameObject wpRoot = new GameObject("Waypoints");
            wpRoot.transform.SetParent(laneGo.transform, false);
            Vector3[] coords =
            {
                new Vector3(0f, -3.65f, 0f),
                new Vector3(laneX, -3.25f, 0f),
                new Vector3(laneX, 0f, 0f),
                new Vector3(laneX, 3.25f, 0f),
                new Vector3(0f, 3.65f, 0f)
            };

            Transform[] wps = new Transform[coords.Length];
            for (int i = 0; i < coords.Length; i++)
            {
                GameObject wp = new GameObject($"WP_{i}");
                wp.transform.SetParent(wpRoot.transform, false);
                wp.transform.position = coords[i];
                wps[i] = wp.transform;
            }

            LaneWaypoints comp = laneGo.AddComponent<LaneWaypoints>();
            comp.Configure(laneId, wps, playerZone, aiZone);
            return comp;
        }

        private static BoxCollider2D CreateSpawnZone(string name, Transform parent, Vector3 pos, Vector2 size, Color tint, Material spriteMat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SteampunkArtGenerator.LoadSprite("SpawnZoneFrame.png");
            sr.sharedMaterial = spriteMat;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.color = tint;
            sr.sortingOrder = -4;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = true;
            return col;
        }

        private static Building PlaceIllustratedBuilding(
            GameObject prefab, Transform parent, string name,
            Team team, BuildingType type, LaneId lane, float hp, float attackRange,
            Vector3 pos, string illustratedSpriteFile, float spriteScale,
            Vector3 hpBarLocalPos, float hpBarWidth, float calloutDirX, Material spriteMat)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = pos;

            Building building = inst.GetComponent<Building>();
            Health health = inst.GetComponent<Health>();
            BuildingCombat combat = inst.GetComponent<BuildingCombat>();

            SetSerializedField(building, "team", team);
            SetSerializedField(building, "buildingType", type);
            SetSerializedField(building, "laneId", lane);
            SetSerializedField(health, "maxHealth", hp);
            SetSerializedField(health, "currentHealth", hp);
            SetSerializedField(combat, "attackRange", attackRange);

            // Replace flat body sprite with our AAA 2.5D illustrated building cutout!
            Transform bodyTf = inst.transform.Find("IntactVisuals/Body");
            if (bodyTf != null)
            {
                bodyTf.localScale = Vector3.one * spriteScale;
                SpriteRenderer sr = bodyTf.GetComponent<SpriteRenderer>();
                sr.sprite = IllustratedArtProcessor.Load(illustratedSpriteFile);
                sr.sharedMaterial = spriteMat;
                sr.color = Color.white;
                sr.sortingOrder = 12;
            }

            // Hide legacy flat gear/turret overlays that would cover the detailed 2.5D citadel art
            HideChild(inst.transform, "IntactVisuals/GearRing");
            HideChild(inst.transform, "IntactVisuals/TurretCoil");

            // Subtle pulsing glow orb placed cleanly at the top spire/crown
            Transform coreTf = inst.transform.Find("IntactVisuals/ReactorCore");
            if (coreTf != null)
            {
                coreTf.localPosition = new Vector3(0f, type == BuildingType.MainFortress ? 0.58f : 0.74f, 0f);
                coreTf.localScale = Vector3.one * (type == BuildingType.MainFortress ? 0.65f : 0.45f);
                SpriteRenderer coreSr = coreTf.GetComponent<SpriteRenderer>();
                coreSr.color = team == Team.Player
                    ? new Color(0.10f, 0.85f, 1f, 0.45f)
                    : new Color(1f, 0.25f, 0.28f, 0.45f);
                coreSr.sortingOrder = 13;
            }

            // FirePoint at top spire crown so energy bolts launch from the Tesla orb!
            Transform firePt = inst.transform.Find("FirePoint");
            if (firePt != null)
            {
                firePt.localPosition = new Vector3(0f, type == BuildingType.MainFortress ? 0.62f : 0.78f, 0f);
            }

            // Upgrade WorldHealthBar with sleek brass frame, optional side callout line, and numeric HP readout ("3000" / "1500")!
            Transform hpBarTf = inst.transform.Find("HealthBar");
            if (hpBarTf != null)
            {
                hpBarTf.localPosition = hpBarLocalPos;
                UpgradeBuildingHealthBar(hpBarTf, hpBarWidth, hp, team, calloutDirX, spriteMat);
            }

            return building;
        }

        private static void UpgradeBuildingHealthBar(
            Transform barRoot, float width, float initialHp, Team team, float calloutDirX, Material spriteMat)
        {
            WorldHealthBar bar = barRoot.GetComponent<WorldHealthBar>();
            Color teamCol = team == Team.Player ? SteampunkArtGenerator.PlayerAether : SteampunkArtGenerator.AiCrimson;

            Transform border = barRoot.Find("Border");
            Transform bg = barRoot.Find("Background");
            Transform fill = barRoot.Find("Fill");
            if (border != null) border.localScale = new Vector3(width + 0.08f, 0.36f, 1f);
            if (bg != null) bg.localScale = new Vector3(width, 0.28f, 1f);
            if (fill != null)
            {
                fill.localScale = new Vector3(width, 0.28f, 1f);
                fill.GetComponent<SpriteRenderer>().color = teamCol;
            }

            // Optional thin brass callout connector line toward the tower (like image.png!)
            if (Mathf.Abs(calloutDirX) > 0.1f)
            {
                GameObject line = new GameObject("CalloutLine");
                line.transform.SetParent(barRoot, false);
                line.transform.localPosition = new Vector3(calloutDirX * 1.15f, 0f, 0f);
                line.transform.localScale = new Vector3(0.55f, 0.035f, 1f);
                SpriteRenderer lsr = line.AddComponent<SpriteRenderer>();
                lsr.sprite = SteampunkArtGenerator.LoadSprite("SolidWhite.png");
                lsr.sharedMaterial = spriteMat;
                lsr.color = SteampunkArtGenerator.BrassGold;
                lsr.sortingOrder = 28;
            }

            // Numeric HP TextMesh ("3000" / "1500") centered inside bar
            GameObject numGo = new GameObject("HPText");
            numGo.transform.SetParent(barRoot, false);
            numGo.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            numGo.transform.localScale = Vector3.one * 0.045f;
            TextMesh tm = numGo.AddComponent<TextMesh>();
            tm.text = Mathf.RoundToInt(initialHp).ToString();
            tm.fontSize = 48;
            tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.white;
            MeshRenderer mr = numGo.GetComponent<MeshRenderer>();
            mr.sortingOrder = 35;

            SetSerializedField(bar, "fullFillWidth", width);
            SetSerializedField(bar, "hpValueText", tm);
        }

        private static BattleHUDController BuildSidePanelHUD(
            Transform canvasRoot, DeckConfig deck, Building playerFortress, Building aiFortress,
            EnergySystem playerEnergy, CardDeck playerDeck, MatchManager matchManager,
            out Text feedbackText, out ResultPanel resultPanel)
        {
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Right Side Panel (576 x 1080 = exact 30% of 1920x1080!)
            GameObject sidePanel = new GameObject("SideHUDPanel");
            sidePanel.transform.SetParent(canvasRoot, false);
            RectTransform spRt = sidePanel.AddComponent<RectTransform>();
            spRt.anchorMin = new Vector2(1f, 0f);
            spRt.anchorMax = new Vector2(1f, 1f);
            spRt.pivot = new Vector2(1f, 0.5f);
            spRt.anchoredPosition = Vector2.zero;
            spRt.sizeDelta = new Vector2(576f, 0f);
            Image spImg = sidePanel.AddComponent<Image>();
            spImg.sprite = IllustratedArtProcessor.Load("SidePanel_BG.png");

            // Subtle gold divider line on left edge of side panel
            GameObject seam = new GameObject("PanelSeam");
            seam.transform.SetParent(sidePanel.transform, false);
            RectTransform smRt = seam.AddComponent<RectTransform>();
            smRt.anchorMin = new Vector2(0f, 0f);
            smRt.anchorMax = new Vector2(0f, 1f);
            smRt.pivot = new Vector2(0f, 0.5f);
            smRt.anchoredPosition = Vector2.zero;
            smRt.sizeDelta = new Vector2(4f, 0f);
            seam.AddComponent<Image>().color = SteampunkArtGenerator.BrassGold;

            // Header: ARCANE TOWERS + Timer + Mute + Menu
            CreateText("HeaderTitle", sidePanel.transform, "ARCANE TOWERS", uiFont, 26, FontStyle.Bold,
                SteampunkArtGenerator.BrassGold, new Vector2(0f, 486f), new Vector2(420f, 36f));

            Text timerText = CreateText("MatchTimerText", sidePanel.transform, "04:00", uiFont, 60, FontStyle.Bold,
                Color.white, new Vector2(0f, 424f), new Vector2(280f, 74f));

            Text doubleBadge = CreateText("DoubleEnergyBadge", sidePanel.transform, "x2 ЕФІР!", uiFont, 22, FontStyle.Bold,
                SteampunkArtGenerator.BrassHighlight, new Vector2(0f, 378f), new Vector2(200f, 32f));
            doubleBadge.gameObject.SetActive(false);

            Button muteBtn = CreateMenuButton("MuteButton", sidePanel.transform, "ЗВУК", uiFont, 18,
                new Vector2(-216f, 434f), new Vector2(96f, 44f), "UI_BrassButton.png", SteampunkArtGenerator.BrassHighlight);

            Button menuBtn = CreateMenuButton("MenuButton", sidePanel.transform, "МЕНЮ", uiFont, 18,
                new Vector2(216f, 434f), new Vector2(96f, 44f), "UI_BrassButton.png", Color.white);

            // Energy Header & 10-Segment Energy Bar (matching image.png!)
            Text eLabel = CreateText("EnergyLabel", sidePanel.transform, "ЕНЕРГІЯ", uiFont, 22, FontStyle.Bold,
                SteampunkArtGenerator.PlayerAetherGlow, new Vector2(-175f, 336f), new Vector2(180f, 32f));
            eLabel.alignment = TextAnchor.MiddleLeft;

            Text energyText = CreateText("EnergyValueText", sidePanel.transform, "5 / 10", uiFont, 24, FontStyle.Bold,
                Color.white, new Vector2(175f, 336f), new Vector2(150f, 32f));
            energyText.alignment = TextAnchor.MiddleRight;

            Image[] energySegments = new Image[10];
            float segStartX = -218f;
            float segStep = 48.5f;
            for (int i = 0; i < 10; i++)
            {
                GameObject segFrame = new GameObject($"EnergySeg_{i + 1}");
                segFrame.transform.SetParent(sidePanel.transform, false);
                RectTransform sfRt = segFrame.AddComponent<RectTransform>();
                sfRt.anchoredPosition = new Vector2(segStartX + i * segStep, 298f);
                sfRt.sizeDelta = new Vector2(42f, 26f);
                segFrame.AddComponent<Image>().color = SteampunkArtGenerator.BrassDark;

                GameObject segFill = new GameObject("Fill");
                segFill.transform.SetParent(segFrame.transform, false);
                RectTransform fillRt = segFill.AddComponent<RectTransform>();
                fillRt.anchorMin = Vector2.zero;
                fillRt.anchorMax = Vector2.one;
                fillRt.offsetMin = new Vector2(2f, 2f);
                fillRt.offsetMax = new Vector2(-2f, -2f);
                Image fillImg = segFill.AddComponent<Image>();
                fillImg.color = i < 5
                    ? new Color(0.08f, 0.78f, 0.94f, 1f)
                    : new Color(0.10f, 0.12f, 0.19f, 0.85f);
                energySegments[i] = fillImg;
            }

            // 2x2 Illustrated Card Grid (4 big portrait cards!)
            CardView[] cardViews = new CardView[4];
            Vector2[] gridPos =
            {
                new Vector2(-124f, 128f),
                new Vector2(124f, 128f),
                new Vector2(-124f, -138f),
                new Vector2(124f, -138f)
            };

            for (int i = 0; i < 4; i++)
            {
                CardData previewCard = deck != null && deck.cards != null && i < deck.cards.Length ? deck.cards[i] : null;
                cardViews[i] = CreateIllustratedCardSlot(sidePanel.transform, i, gridPos[i], uiFont, previewCard);
            }

            // Controls hint
            CreateText("HintTop", sidePanel.transform, "Вибери карту (1–4) й натисни на арену", uiFont, 20, FontStyle.Bold,
                new Color(0.92f, 0.94f, 0.98f, 1f), new Vector2(0f, -310f), new Vector2(510f, 32f));
            CreateText("HintSub", sidePanel.transform, "Твої війська — у нижній половині, заклинання — всюди", uiFont, 17, FontStyle.Normal,
                SteampunkArtGenerator.SlateLight, new Vector2(0f, -338f), new Vector2(510f, 28f));

            // "ДАЛІ" Next 2 Queue Cards Preview (bottom of side panel, matching image.png!)
            CreateText("NextLabel", sidePanel.transform, "ДАЛІ", uiFont, 22, FontStyle.Bold,
                SteampunkArtGenerator.BrassGold, new Vector2(-150f, -424f), new Vector2(110f, 40f));

            Image[] nextIcons = new Image[2];
            Text[] nextCosts = new Text[2];
            for (int i = 0; i < 2; i++)
            {
                CardData qCard = deck != null && deck.cards != null && (4 + i) < deck.cards.Length ? deck.cards[4 + i] : null;
                CreateMiniQueueCard(sidePanel.transform, i, new Vector2(-20f + i * 126f, -424f), uiFont, qCard, out nextIcons[i], out nextCosts[i]);
            }

            // Arena feedback toast (bottom-center of the left 70% arena viewport)
            feedbackText = CreateText("FeedbackText", canvasRoot, "", uiFont, 28, FontStyle.Bold,
                SteampunkArtGenerator.BrassHighlight, new Vector2(-288f, -490f), new Vector2(820f, 48f));

            // ResultPanel overlay
            resultPanel = BuildResultPanelUI(canvasRoot, matchManager, uiFont);

            AddOutlines(canvasRoot.gameObject);

            BattleHUDController hud = canvasRoot.gameObject.AddComponent<BattleHUDController>();
            SetSerializedField(hud, "mainMenuSceneName", "MainMenu");
            SetSerializedField(hud, "menuButton", menuBtn);
            SetSerializedField(hud, "muteButton", muteBtn);
            SetSerializedField(hud, "muteButtonText", muteBtn.GetComponentInChildren<Text>());
            SetSerializedField(hud, "playerMainFortress", playerFortress);
            SetSerializedField(hud, "aiMainFortress", aiFortress);
            SetSerializedField(hud, "playerEnergy", playerEnergy);
            SetSerializedField(hud, "playerDeck", playerDeck);
            SetSerializedField(hud, "timerText", timerText);
            SetSerializedField(hud, "doubleEnergyBadge", doubleBadge);
            SetSerializedField(hud, "energyText", energyText);

            SerializedObject hudSo = new SerializedObject(hud);
            SetObjectArray(hudSo, "energySegments", energySegments);
            SetObjectArray(hudSo, "cardSlots", cardViews);
            SetObjectArray(hudSo, "nextQueueIcons", nextIcons);
            SetObjectArray(hudSo, "nextQueueCosts", nextCosts);
            hudSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hud);

            return hud;
        }

        private static CardView CreateIllustratedCardSlot(Transform parent, int slotIndex, Vector2 pos, Font font, CardData previewCard)
        {
            GameObject slotGo = new GameObject($"CardSlot_{slotIndex + 1}");
            slotGo.transform.SetParent(parent, false);
            RectTransform rt = slotGo.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(232f, 250f);

            // Outer ornate brass border frame
            Image frameImg = slotGo.AddComponent<Image>();
            frameImg.sprite = SteampunkArtGenerator.LoadSprite("UI_CardFrame.png");
            frameImg.type = Image.Type.Sliced;

            Button btn = slotGo.AddComponent<Button>();

            // Full-bleed illustrated portrait inside upper 78% of card!
            GameObject artGo = new GameObject("PortraitArt");
            artGo.transform.SetParent(slotGo.transform, false);
            RectTransform artRt = artGo.AddComponent<RectTransform>();
            artRt.anchorMin = new Vector2(0f, 0f);
            artRt.anchorMax = new Vector2(1f, 1f);
            artRt.offsetMin = new Vector2(10f, 52f);
            artRt.offsetMax = new Vector2(-10f, -10f);
            Image artImg = artGo.AddComponent<Image>();
            artImg.sprite = previewCard != null ? previewCard.icon : null;
            artImg.preserveAspect = false;

            // Bottom dark nameplate strip
            GameObject plateGo = new GameObject("Nameplate");
            plateGo.transform.SetParent(slotGo.transform, false);
            RectTransform plRt = plateGo.AddComponent<RectTransform>();
            plRt.anchorMin = new Vector2(0f, 0f);
            plRt.anchorMax = new Vector2(1f, 0f);
            plRt.pivot = new Vector2(0.5f, 0f);
            plRt.anchoredPosition = new Vector2(0f, 8f);
            plRt.sizeDelta = new Vector2(-18f, 44f);
            plateGo.AddComponent<Image>().color = new Color(0.07f, 0.08f, 0.14f, 0.94f);

            Text nameTxt = CreateText("CardName", plateGo.transform,
                previewCard != null ? previewCard.displayName : $"Карта {slotIndex + 1}",
                font, 24, FontStyle.Bold, SteampunkArtGenerator.BrassHighlight, Vector2.zero, new Vector2(204f, 40f));

            // Cost badge (top-left corner like image.png)
            GameObject badgeGo = new GameObject("CostBadge");
            badgeGo.transform.SetParent(slotGo.transform, false);
            RectTransform bRt = badgeGo.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 1f);
            bRt.anchorMax = new Vector2(0f, 1f);
            bRt.anchoredPosition = new Vector2(28f, -28f);
            bRt.sizeDelta = new Vector2(52f, 52f);
            badgeGo.AddComponent<Image>().sprite = SteampunkArtGenerator.LoadSprite("UI_CostBadge.png");

            Text costTxt = CreateText("CostText", badgeGo.transform,
                previewCard != null ? previewCard.energyCost.ToString() : "0",
                font, 28, FontStyle.Bold, Color.white, Vector2.zero, new Vector2(46f, 46f));

            // Hotkey badge "1".."4" (top-right corner like image.png)
            GameObject hkGo = new GameObject("HotkeyBadge");
            hkGo.transform.SetParent(slotGo.transform, false);
            RectTransform hkRt = hkGo.AddComponent<RectTransform>();
            hkRt.anchorMin = new Vector2(1f, 1f);
            hkRt.anchorMax = new Vector2(1f, 1f);
            hkRt.anchoredPosition = new Vector2(-24f, -24f);
            hkRt.sizeDelta = new Vector2(34f, 34f);
            hkGo.AddComponent<Image>().color = new Color(0.06f, 0.07f, 0.13f, 0.85f);

            Text hkTxt = CreateText("HotkeyText", hkGo.transform, (slotIndex + 1).ToString(),
                font, 20, FontStyle.Bold, SteampunkArtGenerator.BrassGold, Vector2.zero, new Vector2(30f, 30f));

            // Disabled overlay
            GameObject disGo = new GameObject("DisabledOverlay");
            disGo.transform.SetParent(slotGo.transform, false);
            RectTransform dRt = disGo.AddComponent<RectTransform>();
            dRt.anchorMin = Vector2.zero;
            dRt.anchorMax = Vector2.one;
            dRt.offsetMin = new Vector2(6f, 6f);
            dRt.offsetMax = new Vector2(-6f, -6f);
            Image disImg = disGo.AddComponent<Image>();
            disImg.color = new Color(0.04f, 0.05f, 0.09f, 0.62f);
            disImg.raycastTarget = false;
            disImg.enabled = false;

            // Selection glow
            GameObject selGo = new GameObject("SelectionHighlight");
            selGo.transform.SetParent(slotGo.transform, false);
            RectTransform sRt = selGo.AddComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            Image selImg = selGo.AddComponent<Image>();
            selImg.sprite = SteampunkArtGenerator.LoadSprite("UI_CardSelectGlow.png");
            selImg.type = Image.Type.Sliced;
            selImg.raycastTarget = false;
            selGo.SetActive(false);

            CardView view = slotGo.AddComponent<CardView>();
            SetSerializedField(view, "slotIndex", slotIndex);
            SetSerializedField(view, "button", btn);
            SetSerializedField(view, "iconImage", artImg);
            SetSerializedField(view, "nameText", nameTxt);
            SetSerializedField(view, "costText", costTxt);
            SetSerializedField(view, "hotkeyText", hkTxt);
            SetSerializedField(view, "selectionHighlight", selGo);
            SetSerializedField(view, "disabledOverlay", disImg);
            return view;
        }

        private static void CreateMiniQueueCard(
            Transform parent, int idx, Vector2 pos, Font font, CardData qCard,
            out Image iconOut, out Text costOut)
        {
            GameObject go = new GameObject($"NextQueueCard_{idx + 1}");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(104f, 104f);

            Image frame = go.AddComponent<Image>();
            frame.sprite = SteampunkArtGenerator.LoadSprite("UI_CardFrame.png");
            frame.type = Image.Type.Sliced;

            GameObject artGo = new GameObject("Icon");
            artGo.transform.SetParent(go.transform, false);
            RectTransform aRt = artGo.AddComponent<RectTransform>();
            aRt.anchorMin = Vector2.zero;
            aRt.anchorMax = Vector2.one;
            aRt.offsetMin = new Vector2(7f, 7f);
            aRt.offsetMax = new Vector2(-7f, -7f);
            iconOut = artGo.AddComponent<Image>();
            iconOut.sprite = qCard != null ? qCard.icon : null;

            GameObject badge = new GameObject("Cost");
            badge.transform.SetParent(go.transform, false);
            RectTransform bRt = badge.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(1f, 0f);
            bRt.anchorMax = new Vector2(1f, 0f);
            bRt.anchoredPosition = new Vector2(-18f, 18f);
            bRt.sizeDelta = new Vector2(34f, 34f);
            badge.AddComponent<Image>().sprite = SteampunkArtGenerator.LoadSprite("UI_CostBadge.png");

            costOut = CreateText("CostNum", badge.transform, qCard != null ? qCard.energyCost.ToString() : "",
                font, 20, FontStyle.Bold, Color.white, Vector2.zero, new Vector2(30f, 30f));
        }

        private static ResultPanel BuildResultPanelUI(Transform canvasRoot, MatchManager matchManager, Font font)
        {
            GameObject overlay = new GameObject("ResultPanel");
            overlay.transform.SetParent(canvasRoot, false);
            RectTransform ovRt = overlay.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            overlay.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.08f, 0.78f);

            GameObject modal = new GameObject("ModalBox");
            modal.transform.SetParent(overlay.transform, false);
            RectTransform mRt = modal.AddComponent<RectTransform>();
            mRt.sizeDelta = new Vector2(760f, 540f);
            Image mImg = modal.AddComponent<Image>();
            mImg.sprite = SteampunkArtGenerator.LoadSprite("UI_BrassPanel.png");
            mImg.type = Image.Type.Sliced;

            Text title = CreateText("ResultTitleText", modal.transform, "VICTORY", font, 76, FontStyle.Bold,
                SteampunkArtGenerator.PlayerAetherGlow, new Vector2(0f, 155f), new Vector2(680f, 96f));
            Text reason = CreateText("ResultReasonText", modal.transform, "Ворожу Реакторну Фортецю знищено!", font, 28, FontStyle.Normal,
                new Color(0.92f, 0.94f, 0.98f, 1f), new Vector2(0f, 45f), new Vector2(660f, 84f));

            Button restartBtn = CreateMenuButton("RestartButton", modal.transform, "RESTART", font, 32,
                new Vector2(0f, -80f), new Vector2(400f, 82f), "UI_BrassButton_Primary.png", Color.white);
            Button menuBtn = CreateMenuButton("MainMenuButton", modal.transform, "MAIN MENU", font, 26,
                new Vector2(0f, -182f), new Vector2(310f, 66f), "UI_BrassButton.png", SteampunkArtGenerator.BrassHighlight);

            ResultPanel rp = overlay.AddComponent<ResultPanel>();
            SetSerializedField(rp, "matchManager", matchManager);
            SetSerializedField(rp, "panelRoot", overlay);
            SetSerializedField(rp, "titleText", title);
            SetSerializedField(rp, "reasonText", reason);
            SetSerializedField(rp, "restartButton", restartBtn);
            SetSerializedField(rp, "mainMenuButton", menuBtn);

            overlay.SetActive(false);
            return rp;
        }

        // ==================== SCREENSHOT CAPTURE (1920x1080) ====================

        private static void CaptureBattlePreview(string outputPath)
        {
            EditorSceneManager.OpenScene(BattleArenaScenePath, OpenSceneMode.Single);

            // Temporary showcase of units on both lanes (not saved!)
            GameObject showcase = new GameObject("_TempFullHDShowcase");
            SpawnPreviewUnit("Assets/Prefabs/Units/Warrior.prefab", showcase.transform, new Vector3(-3.76f, -1.2f, 0f), SteampunkArtGenerator.PlayerAether);
            SpawnPreviewUnit("Assets/Prefabs/Units/Archer.prefab", showcase.transform, new Vector3(-3.05f, -1.95f, 0f), SteampunkArtGenerator.PlayerAether);
            SpawnPreviewUnit("Assets/Prefabs/Units/Golem.prefab", showcase.transform, new Vector3(3.76f, -0.5f, 0f), SteampunkArtGenerator.PlayerAether);
            SpawnPreviewUnit("Assets/Prefabs/Units/Drone.prefab", showcase.transform, new Vector3(2.90f, 0.55f, 0f), SteampunkArtGenerator.PlayerAether);
            SpawnPreviewUnit("Assets/Prefabs/Units/Warrior.prefab", showcase.transform, new Vector3(-3.76f, 1.3f, 0f), SteampunkArtGenerator.AiCrimson);

            RenderFullHDScreenshot(outputPath);
            Object.DestroyImmediate(showcase);
        }

        private static void SpawnPreviewUnit(string prefabPath, Transform parent, Vector3 pos, Color teamCol)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = pos;
            Transform accent = inst.transform.Find("VisualRoot/TeamAccent");
            if (accent != null) accent.GetComponent<SpriteRenderer>().color = teamCol;
            Transform fill = inst.transform.Find("HealthBar/Fill");
            if (fill != null) fill.GetComponent<SpriteRenderer>().color = teamCol;
        }

        private static void RenderFullHDScreenshot(string outputPath)
        {
            Camera cam = Camera.main;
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

            RenderTexture rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();

            RenderTexture prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();

            cam.targetTexture = null;
            RenderTexture.active = prevActive;
            Object.DestroyImmediate(rt);

            File.WriteAllBytes(outputPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            for (int i = 0; i < canvases.Length; i++)
            {
                canvases[i].renderMode = prevModes[i];
            }

            Debug.Log($"[ArcaneTowers] Captured 1920x1080 screenshot: {outputPath}");
        }

        // ==================== HELPERS ====================

        private static Camera CreateMainCamera(Vector3 pos, float orthoSize, Color bgColor)
        {
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = pos;
            Camera cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.backgroundColor = bgColor;
            cam.clearFlags = CameraClearFlags.SolidColor;
            go.AddComponent<AudioListener>();
            return cam;
        }

        private static void CreateGlobalLight2D()
        {
            GameObject go = new GameObject("Global Light 2D");
            Light2D light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
        }

        private static void CreateEventSystem()
        {
            GameObject go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        private static Canvas CreateFullHDCanvas(string name)
        {
            GameObject go = new GameObject(name);
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 100;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        private static void CreateAudioManager()
        {
            GameObject go = new GameObject("AudioManager");
            AudioSource musicSource = go.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            AudioSource sfxSource = go.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            AudioManager am = go.AddComponent<AudioManager>();
            SetSerializedField(am, "musicSource", musicSource);
            SetSerializedField(am, "sfxSource", sfxSource);
            SetSerializedField(am, "backgroundMusic", SteampunkAudioGenerator.LoadMusic("ClockworkAether_Theme.wav"));
            SetSerializedField(am, "cardSelectClip", SteampunkAudioGenerator.LoadSfx("SFX_CardSelect.wav"));
            SetSerializedField(am, "cardDeployClip", SteampunkAudioGenerator.LoadSfx("SFX_CardDeploy.wav"));
            SetSerializedField(am, "meleeHitClip", SteampunkAudioGenerator.LoadSfx("SFX_MeleeHit.wav"));
            SetSerializedField(am, "rangedShotClip", SteampunkAudioGenerator.LoadSfx("SFX_RangedShot.wav"));
            SetSerializedField(am, "towerShotClip", SteampunkAudioGenerator.LoadSfx("SFX_TowerShot.wav"));
            SetSerializedField(am, "fireballClip", SteampunkAudioGenerator.LoadSfx("SFX_Fireball.wav"));
            SetSerializedField(am, "healClip", SteampunkAudioGenerator.LoadSfx("SFX_Heal.wav"));
            SetSerializedField(am, "towerDestroyClip", SteampunkAudioGenerator.LoadSfx("SFX_TowerDestroy.wav"));
            SetSerializedField(am, "victoryClip", SteampunkAudioGenerator.LoadSfx("SFX_Victory.wav"));
            SetSerializedField(am, "defeatClip", SteampunkAudioGenerator.LoadSfx("SFX_Defeat.wav"));
            SetSerializedField(am, "drawClip", SteampunkAudioGenerator.LoadSfx("SFX_Draw.wav"));
            SetSerializedField(am, "invalidClickClip", SteampunkAudioGenerator.LoadSfx("SFX_InvalidClick.wav"));
        }

        private static T CreateChild<T>(Transform parent, string name) where T : Component
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<T>();
        }

        private static T LoadPrefabComp<T>(string path) where T : Component
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return go != null ? go.GetComponent<T>() : null;
        }

        private static void HideChild(Transform parent, string childPath)
        {
            Transform tf = parent.Find(childPath);
            if (tf != null) tf.gameObject.SetActive(false);
        }

        private static Text CreateText(string name, Transform parent, string text, Font font, int size, FontStyle style, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            Text t = go.AddComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static Button CreateMenuButton(string name, Transform parent, string label, Font font, int fontSize, Vector2 pos, Vector2 size, string spriteFile, Color textCol)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = SteampunkArtGenerator.LoadSprite(spriteFile);
            img.type = Image.Type.Sliced;

            Button btn = go.AddComponent<Button>();
            CreateText("Label", go.transform, label, font, fontSize, FontStyle.Bold, textCol, Vector2.zero, size);
            return btn;
        }

        private static void AddOutlines(GameObject root)
        {
            foreach (Text t in root.GetComponentsInChildren<Text>(true))
            {
                if (t.GetComponent<Outline>() == null)
                {
                    Outline o = t.gameObject.AddComponent<Outline>();
                    o.effectColor = new Color(0.02f, 0.03f, 0.06f, 0.90f);
                    o.effectDistance = new Vector2(1.6f, -1.6f);
                }
            }
        }

        private static void SetObjectArray<T>(SerializedObject so, string propName, T[] values) where T : Object
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null) return;
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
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
                case Vector2 v2: prop.vector2Value = v2; break;
                case Color c: prop.colorValue = c; break;
                case System.Enum e: prop.intValue = System.Convert.ToInt32(e); break;
                case Object obj: prop.objectReferenceValue = obj; break;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }
}
