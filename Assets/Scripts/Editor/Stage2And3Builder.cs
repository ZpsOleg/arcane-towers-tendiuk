using System.IO;
using ArcaneTowers.Core;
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
    /// Builds Stage 2 (MainMenu & BattleArena scenes, camera, Canvas, EventSystem, arena, lanes,
    /// waypoints, spawn zones, Build Settings) and Stage 3 (6 editable building prefabs/instances,
    /// Health, WorldHealthBar, BuildingCombat, Projectile) using UnityEditor APIs.
    /// </summary>
    public static class Stage2And3Builder
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string BattleArenaScenePath = "Assets/Scenes/BattleArena.unity";
        private const string PrefabsRoot = "Assets/Prefabs";
        private const string ProjectilePrefabPath = "Assets/Prefabs/Projectiles/AetherBolt.prefab";
        private const string MainFortressPrefabPath = "Assets/Prefabs/Buildings/MainFortress.prefab";
        private const string DefenseTowerPrefabPath = "Assets/Prefabs/Buildings/DefenseTower.prefab";
        private const string SpriteUnlitMaterialPath = "Assets/Art/Materials/SteampunkSpriteUnlit.mat";
        private static Material sharedSpriteMaterial;

        [MenuItem("Arcane Towers/Build Stage 2 & 3 (Scenes, Arena, Buildings)")]
        public static void BuildAll()
        {
            EnsureFolders();
            ConfigurePortraitPlayerSettings();
            SteampunkArtGenerator.GenerateAllSprites();
            sharedSpriteMaterial = CreateOrLoadSpriteUnlitMaterial();

            Projectile boltPrefab = CreateProjectilePrefab();
            GameObject fortressPrefab = CreateBuildingPrefab(
                MainFortressPrefabPath,
                "MainFortress",
                BuildingType.MainFortress,
                3000f,
                110f,
                4.5f,
                0.95f,
                "MainFortress_Intact.png",
                1.18f,
                1.55f,
                1.18f,
                boltPrefab);

            GameObject towerPrefab = CreateBuildingPrefab(
                DefenseTowerPrefabPath,
                "DefenseTower",
                BuildingType.DefenseTower,
                1500f,
                90f,
                3.6f,
                0.85f,
                "DefenseTower_Intact.png",
                0.95f,
                1.20f,
                0.88f,
                boltPrefab);

            BuildMainMenuScene();
            BuildBattleArenaScene(fortressPrefab, towerPrefab);
            ConfigureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArcaneTowers] Stage 2 & 3 build completed successfully.");
        }

        public static void BuildAllAndCaptureScreenshots()
        {
            BuildAll();

            string screenshotDir = Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
                ".gemini", "antigravity", "brain", "7973ae6b-9d1a-4b96-a68c-4b7936c0a8f1");
            Directory.CreateDirectory(screenshotDir);

            CaptureSceneScreenshot(MainMenuScenePath, Path.Combine(screenshotDir, "stage2_main_menu.png"));
            CaptureSceneScreenshot(BattleArenaScenePath, Path.Combine(screenshotDir, "stage2_3_battle_arena.png"));
        }

        private static void ConfigurePortraitPlayerSettings()
        {
            PlayerSettings.defaultScreenWidth = 720;
            PlayerSettings.defaultScreenHeight = 1280;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/Scenes",
                "Assets/Prefabs",
                "Assets/Prefabs/Buildings",
                "Assets/Prefabs/Projectiles",
                "Assets/Prefabs/Units",
                "Assets/Prefabs/UI",
                "Assets/Prefabs/VFX",
                "Assets/Art",
                "Assets/Art/Materials",
                "Assets/Art/Sprites",
                "Assets/Art/Sprites/Steampunk",
                "Assets/ScriptableObjects",
                "Assets/ScriptableObjects/Units",
                "Assets/ScriptableObjects/Cards",
                "Assets/Audio",
                "Assets/Audio/Music",
                "Assets/Audio/SFX"
            };

            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }
        }

        private static Projectile CreateProjectilePrefab()
        {
            GameObject go = new GameObject("AetherBolt");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SteampunkArtGenerator.LoadSprite("AetherBolt.png");
            sr.sharedMaterial = sharedSpriteMaterial;
            sr.sortingOrder = 25;
            go.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

            Projectile proj = go.AddComponent<Projectile>();
            SetSerializedField(proj, "spriteRenderer", sr);
            SetSerializedField(proj, "speed", 10f);
            SetSerializedField(proj, "hitDistance", 0.25f);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, ProjectilePrefabPath);
            Object.DestroyImmediate(go);
            return saved.GetComponent<Projectile>();
        }

        private static GameObject CreateBuildingPrefab(
            string path,
            string prefabName,
            BuildingType type,
            float maxHp,
            float damage,
            float range,
            float cooldown,
            string bodySpriteName,
            float visualScale,
            float barWidth,
            float barYOffset,
            Projectile boltPrefab)
        {
            GameObject root = new GameObject(prefabName);

            Health health = root.AddComponent<Health>();
            SetSerializedField(health, "maxHealth", maxHp);
            SetSerializedField(health, "currentHealth", maxHp);

            Building building = root.AddComponent<Building>();
            BuildingCombat combat = root.AddComponent<BuildingCombat>();

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(visualScale * 0.85f, visualScale * 0.85f);
            col.isTrigger = true;

            // Intact visuals container
            GameObject intact = new GameObject("IntactVisuals");
            intact.transform.SetParent(root.transform, false);

            GameObject bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(intact.transform, false);
            SpriteRenderer bodySr = bodyGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = SteampunkArtGenerator.LoadSprite(bodySpriteName);
            bodySr.sharedMaterial = sharedSpriteMaterial;
            bodySr.sortingOrder = 10;
            bodyGo.transform.localScale = Vector3.one * visualScale;

            GameObject coreGo = new GameObject("ReactorCore");
            coreGo.transform.SetParent(intact.transform, false);
            SpriteRenderer coreSr = coreGo.AddComponent<SpriteRenderer>();
            coreSr.sprite = SteampunkArtGenerator.LoadSprite("ReactorCore.png");
            coreSr.sharedMaterial = sharedSpriteMaterial;
            coreSr.color = SteampunkArtGenerator.PlayerAether;
            coreSr.sortingOrder = 12;
            coreGo.transform.localScale = Vector3.one * (visualScale * 0.52f);

            GameObject turretGo = new GameObject("TurretCoil");
            turretGo.transform.SetParent(intact.transform, false);
            SpriteRenderer turretSr = turretGo.AddComponent<SpriteRenderer>();
            turretSr.sprite = SteampunkArtGenerator.LoadSprite("TurretCoil.png");
            turretSr.sharedMaterial = sharedSpriteMaterial;
            turretSr.sortingOrder = 14;
            turretGo.transform.localScale = Vector3.one * (visualScale * 0.55f);

            GameObject firePointGo = new GameObject("FirePoint");
            firePointGo.transform.SetParent(root.transform, false);
            firePointGo.transform.localPosition = Vector3.zero;

            // Ruined visuals container (hidden while intact)
            GameObject ruined = new GameObject("RuinedVisuals");
            ruined.transform.SetParent(root.transform, false);
            SpriteRenderer ruinedSr = ruined.AddComponent<SpriteRenderer>();
            ruinedSr.sprite = SteampunkArtGenerator.LoadSprite("BuildingRuins.png");
            ruinedSr.sharedMaterial = sharedSpriteMaterial;
            ruinedSr.sortingOrder = 9;
            ruined.transform.localScale = Vector3.one * visualScale;
            ruined.SetActive(false);

            // World-space Health Bar
            WorldHealthBar healthBar = CreateWorldHealthBar(root.transform, barWidth, barYOffset);

            // Wire Building serialized fields
            SetSerializedField(building, "buildingType", type);
            SetSerializedField(building, "health", health);
            SetSerializedField(building, "bodyRenderer", bodySr);
            SetSerializedField(building, "coreRenderer", coreSr);
            SetSerializedField(building, "healthBar", healthBar);
            SetSerializedField(building, "intactVisuals", intact);
            SetSerializedField(building, "ruinedVisuals", ruined);

            // Wire BuildingCombat serialized fields
            SetSerializedField(combat, "building", building);
            SetSerializedField(combat, "damage", damage);
            SetSerializedField(combat, "attackRange", range);
            SetSerializedField(combat, "attackCooldown", cooldown);
            SetSerializedField(combat, "allowedTargets", TargetTypeMask.GroundAndAir);
            SetSerializedField(combat, "firePoint", firePointGo.transform);
            SetSerializedField(combat, "turretVisual", turretGo.transform);
            SetSerializedField(combat, "projectilePrefab", boltPrefab);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static WorldHealthBar CreateWorldHealthBar(Transform parent, float width, float yOffset)
        {
            GameObject barRoot = new GameObject("HealthBar");
            barRoot.transform.SetParent(parent, false);
            barRoot.transform.localPosition = new Vector3(0f, yOffset, 0f);

            Sprite whiteSprite = SteampunkArtGenerator.LoadSprite("SolidWhite.png");

            GameObject borderGo = new GameObject("Border");
            borderGo.transform.SetParent(barRoot.transform, false);
            SpriteRenderer borderSr = borderGo.AddComponent<SpriteRenderer>();
            borderSr.sprite = whiteSprite;
            borderSr.sharedMaterial = sharedSpriteMaterial;
            borderSr.color = SteampunkArtGenerator.BrassGold;
            borderSr.sortingOrder = 29;
            borderGo.transform.localScale = new Vector3(width + 0.08f, 0.22f, 1f);

            GameObject bgGo = new GameObject("Background");
            bgGo.transform.SetParent(barRoot.transform, false);
            SpriteRenderer bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = whiteSprite;
            bgSr.sharedMaterial = sharedSpriteMaterial;
            bgSr.color = SteampunkArtGenerator.SlateDark;
            bgSr.sortingOrder = 30;
            bgGo.transform.localScale = new Vector3(width, 0.14f, 1f);

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(barRoot.transform, false);
            SpriteRenderer fillSr = fillGo.AddComponent<SpriteRenderer>();
            fillSr.sprite = whiteSprite;
            fillSr.sharedMaterial = sharedSpriteMaterial;
            fillSr.color = SteampunkArtGenerator.PlayerAether;
            fillSr.sortingOrder = 31;
            fillGo.transform.localScale = new Vector3(width, 0.14f, 1f);

            WorldHealthBar bar = barRoot.AddComponent<WorldHealthBar>();
            SetSerializedField(bar, "fillTransform", fillGo.transform);
            SetSerializedField(bar, "fillRenderer", fillSr);
            SetSerializedField(bar, "barRoot", barRoot);
            SetSerializedField(bar, "fullFillWidth", width);

            return bar;
        }

        private static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Portrait 9:16 Camera & URP 2D Global Light
            CreateMainCamera(new Vector3(0f, 0f, -10f), 9.6f, SteampunkArtGenerator.SlateDark);
            CreateGlobalLight2D();

            // Decorative steampunk portrait background
            GameObject bg = CreateSpriteObject("MenuBackdrop", null, "SkyCloudBackdrop.png",
                Vector3.zero, new Vector3(1.6f, 2.6f, 1f), Color.white, -10);

            // Subtle decorative towers silhouette top & bottom
            CreateSpriteObject("Decor_TopFortress", bg.transform, "MainFortress_Intact.png",
                new Vector3(0f, 2.3f, 0f), new Vector3(1.15f, 0.72f, 1f), new Color(1f, 1f, 1f, 0.22f), -5);
            CreateSpriteObject("Decor_BottomFortress", bg.transform, "MainFortress_Intact.png",
                new Vector3(0f, -2.3f, 0f), new Vector3(1.15f, 0.72f, 1f), new Color(1f, 1f, 1f, 0.22f), -5);

            // EventSystem (New Input System)
            CreateEventSystem();

            // Portrait Canvas (1080x1920)
            Canvas canvas = CreateScreenCanvas("MainMenuCanvas");
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Center Steampunk Brass Panel
            GameObject panel = CreateUIPanel("TitlePanel", canvas.transform, "UI_BrassPanel.png",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 920f), Color.white);

            CreateUIText("TitleText", panel.transform, "ARCANE\nTOWERS", uiFont, 86, FontStyle.Bold,
                SteampunkArtGenerator.BrassGold, new Vector2(0f, 255f), new Vector2(800f, 210f));

            CreateUIText("SubtitleText", panel.transform, "ГОДИННИКОВИЙ ЕФІР  •  ТАКТИЧНА АРЕНА", uiFont, 28, FontStyle.Bold,
                SteampunkArtGenerator.PlayerAetherGlow, new Vector2(0f, 105f), new Vector2(800f, 52f));

            CreateUIText("InfoText", panel.transform,
                "Знищ ворожу Реакторну Фортецю за 4 хвилини.\nКеруй ефірною енергією, викликай війська\nта застосовуй заклинання.",
                uiFont, 28, FontStyle.Normal, new Color(0.86f, 0.88f, 0.93f, 1f),
                new Vector2(0f, -25f), new Vector2(760f, 150f));

            Button startBtn = CreateUIButton("StartBattleButton", panel.transform, "START BATTLE", uiFont, 40,
                new Vector2(0f, -205f), new Vector2(540f, 110f), Color.white, Color.white, "UI_BrassButton_Primary.png");

            Button quitBtn = CreateUIButton("QuitButton", panel.transform, "QUIT", uiFont, 32,
                new Vector2(0f, -345f), new Vector2(360f, 84f), Color.white, Color.white);

            MainMenuUI menuUi = canvas.gameObject.AddComponent<MainMenuUI>();
            SetSerializedField(menuUi, "battleSceneName", "BattleArena");
            SetSerializedField(menuUi, "startBattleButton", startBtn);
            SetSerializedField(menuUi, "quitButton", quitBtn);

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static void BuildBattleArenaScene(GameObject fortressPrefab, GameObject towerPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Portrait 9:16 Camera: orthoSize 10.6 => visible X in [-5.96, +5.96], Y in [-11.7, +9.5]
            // Playable Arena occupies X in [-5.6, +5.6], Y in [-7.4, +7.4] -> zero HUD overlap!
            CreateMainCamera(new Vector3(0f, -1.1f, -10f), 10.6f, SteampunkArtGenerator.SlateDark);
            CreateGlobalLight2D();

            // 1. Arena Hierarchy
            GameObject arenaRoot = new GameObject("Arena");

            // Full 9:16 portrait sky backdrop
            CreateSpriteObject("SkyBackdrop", arenaRoot.transform, "SkyCloudBackdrop.png",
                new Vector3(0f, -1.1f, 0f), new Vector3(1.8f, 2.8f, 1f), Color.white, -20);

            // Arena Outer Brass Frame
            CreateSpriteObject("ArenaBrassBorder", arenaRoot.transform, "SolidWhite.png",
                Vector3.zero, new Vector3(11.5f, 15.1f, 1f), SteampunkArtGenerator.BrassGold, -12);

            // Player Half Floor (Bottom) & AI Half Floor (Top)
            GameObject playerHalf = CreateTiledSprite("PlayerHalfFloor", arenaRoot.transform, "ArenaStoneTile.png",
                new Vector3(0f, -3.7f, 0f), new Vector2(11.2f, 7.4f), new Color(0.92f, 0.97f, 1.0f, 1f), -10);
            GameObject aiHalf = CreateTiledSprite("AIHalfFloor", arenaRoot.transform, "ArenaStoneTile.png",
                new Vector3(0f, 3.7f, 0f), new Vector2(11.2f, 7.4f), new Color(1.0f, 0.91f, 0.92f, 1f), -10);

            // Team accent trim lines along bottom and top edges
            CreateSpriteObject("PlayerBaseTrim", playerHalf.transform, "SolidWhite.png",
                new Vector3(0f, -3.62f, 0f), new Vector3(11.2f, 0.16f, 1f), SteampunkArtGenerator.PlayerAether, -8);
            CreateSpriteObject("AIBaseTrim", aiHalf.transform, "SolidWhite.png",
                new Vector3(0f, 3.62f, 0f), new Vector3(11.2f, 0.16f, 1f), SteampunkArtGenerator.AiCrimson, -8);

            // Center Divider (Aether Chasm)
            CreateTiledSprite("CenterDivider_AetherChasm", arenaRoot.transform, "AetherChasm.png",
                Vector3.zero, new Vector2(11.2f, 1.0f), Color.white, -6);

            // Two Lanes (Left & Right) + Bridges + Waypoints + Spawn Zones
            GameObject lanesRoot = new GameObject("Lanes");
            lanesRoot.transform.SetParent(arenaRoot.transform, false);

            CreateLane(lanesRoot.transform, LaneId.Left, -3.1f);
            CreateLane(lanesRoot.transform, LaneId.Right, 3.1f);

            // 2. Buildings Hierarchy (6 editable prefab instances)
            GameObject buildingsRoot = new GameObject("Buildings");

            Building playerFortress = PlaceBuilding(
                fortressPrefab, buildingsRoot.transform, "Player_MainFortress",
                Team.Player, BuildingType.MainFortress, LaneId.Left, 3000f, new Vector3(0f, -5.55f, 0f));
            PlaceBuilding(
                towerPrefab, buildingsRoot.transform, "Player_LeftTower",
                Team.Player, BuildingType.DefenseTower, LaneId.Left, 1500f, new Vector3(-3.1f, -3.4f, 0f));
            PlaceBuilding(
                towerPrefab, buildingsRoot.transform, "Player_RightTower",
                Team.Player, BuildingType.DefenseTower, LaneId.Right, 1500f, new Vector3(3.1f, -3.4f, 0f));

            Building aiFortress = PlaceBuilding(
                fortressPrefab, buildingsRoot.transform, "AI_MainFortress",
                Team.AI, BuildingType.MainFortress, LaneId.Left, 3000f, new Vector3(0f, 5.55f, 0f));
            PlaceBuilding(
                towerPrefab, buildingsRoot.transform, "AI_LeftTower",
                Team.AI, BuildingType.DefenseTower, LaneId.Left, 1500f, new Vector3(-3.1f, 3.4f, 0f));
            PlaceBuilding(
                towerPrefab, buildingsRoot.transform, "AI_RightTower",
                Team.AI, BuildingType.DefenseTower, LaneId.Right, 1500f, new Vector3(3.1f, 3.4f, 0f));

            // 3. EventSystem (New Input System)
            CreateEventSystem();

            // 4. Portrait Battle HUD Canvas (strictly in top & bottom margins — zero overlap with arena!)
            BuildBattleHUD(playerFortress, aiFortress);

            EditorSceneManager.SaveScene(scene, BattleArenaScenePath);
        }

        private static void CreateLane(Transform parent, LaneId laneId, float laneX)
        {
            string laneName = laneId == LaneId.Left ? "LeftLane" : "RightLane";
            GameObject laneGo = new GameObject(laneName);
            laneGo.transform.SetParent(parent, false);

            // Copper-stone road visual running along the lane
            CreateTiledSprite($"{laneName}_Road", laneGo.transform, "LaneCopperRail.png",
                new Vector3(laneX, 0f, 0f), new Vector2(1.45f, 11.6f), Color.white, -9);

            // Horizontal connector road to fortresses
            float connectorX = laneX * 0.5f;
            float connectorWidth = Mathf.Abs(laneX);
            CreateTiledSprite($"{laneName}_PlayerConnector", laneGo.transform, "LaneCopperRail.png",
                new Vector3(connectorX, -5.55f, 0f), new Vector2(connectorWidth, 1.0f), Color.white, -9);
            CreateTiledSprite($"{laneName}_AIConnector", laneGo.transform, "LaneCopperRail.png",
                new Vector3(connectorX, 5.55f, 0f), new Vector2(connectorWidth, 1.0f), Color.white, -9);

            // Brass bridge across the center chasm
            CreateSpriteObject($"{laneName}_Bridge", laneGo.transform, "BrassBridge.png",
                new Vector3(laneX, 0f, 0f), new Vector3(0.65f, 0.48f, 1f), Color.white, -5);

            // Spawn Zones (Player bottom half, AI top half)
            BoxCollider2D playerZone = CreateSpawnZone(
                $"{laneName}_PlayerSpawnZone", laneGo.transform,
                new Vector3(laneX, -1.7f, 0f), new Vector2(4.4f, 1.75f),
                new Color(SteampunkArtGenerator.PlayerAether.r, SteampunkArtGenerator.PlayerAether.g, SteampunkArtGenerator.PlayerAether.b, 0.55f));

            BoxCollider2D aiZone = CreateSpawnZone(
                $"{laneName}_AISpawnZone", laneGo.transform,
                new Vector3(laneX, 1.7f, 0f), new Vector2(4.4f, 1.75f),
                new Color(SteampunkArtGenerator.AiCrimson.r, SteampunkArtGenerator.AiCrimson.g, SteampunkArtGenerator.AiCrimson.b, 0.40f));

            // Waypoints (5 editable Transforms from Player side to AI side)
            GameObject wpRoot = new GameObject("Waypoints");
            wpRoot.transform.SetParent(laneGo.transform, false);

            Vector3[] coords =
            {
                new Vector3(0f, -5.55f, 0f),
                new Vector3(laneX, -3.4f, 0f),
                new Vector3(laneX, 0f, 0f),
                new Vector3(laneX, 3.4f, 0f),
                new Vector3(0f, 5.55f, 0f)
            };

            Transform[] wpTransforms = new Transform[coords.Length];
            for (int i = 0; i < coords.Length; i++)
            {
                GameObject wp = new GameObject($"WP_{i}");
                wp.transform.SetParent(wpRoot.transform, false);
                wp.transform.position = coords[i];
                wpTransforms[i] = wp.transform;
            }

            LaneWaypoints laneComp = laneGo.AddComponent<LaneWaypoints>();
            laneComp.Configure(laneId, wpTransforms, playerZone, aiZone);
        }

        private static BoxCollider2D CreateSpawnZone(string name, Transform parent, Vector3 pos, Vector2 size, Color tint)
        {
            GameObject zoneGo = new GameObject(name);
            zoneGo.transform.SetParent(parent, false);
            zoneGo.transform.position = pos;

            SpriteRenderer sr = zoneGo.AddComponent<SpriteRenderer>();
            sr.sprite = SteampunkArtGenerator.LoadSprite("SpawnZoneFrame.png");
            sr.sharedMaterial = sharedSpriteMaterial;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.color = tint;
            sr.sortingOrder = -4;

            BoxCollider2D col = zoneGo.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = true;

            return col;
        }

        private static Building PlaceBuilding(
            GameObject prefab,
            Transform parent,
            string instanceName,
            Team team,
            BuildingType type,
            LaneId lane,
            float hp,
            Vector3 position)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = instanceName;
            instance.transform.position = position;

            Building building = instance.GetComponent<Building>();
            Health health = instance.GetComponent<Health>();

            SetSerializedField(building, "team", team);
            SetSerializedField(building, "buildingType", type);
            SetSerializedField(building, "laneId", lane);
            SetSerializedField(health, "maxHealth", hp);
            SetSerializedField(health, "currentHealth", hp);

            // Team-specific visual tinting on ReactorCore & Body subtle rim
            Transform coreTransform = instance.transform.Find("IntactVisuals/ReactorCore");
            if (coreTransform != null)
            {
                SpriteRenderer coreSr = coreTransform.GetComponent<SpriteRenderer>();
                if (coreSr != null)
                {
                    coreSr.color = team == Team.Player
                        ? SteampunkArtGenerator.PlayerAether
                        : SteampunkArtGenerator.AiCrimson;
                }
            }

            Transform bodyTransform = instance.transform.Find("IntactVisuals/Body");
            if (bodyTransform != null)
            {
                SpriteRenderer bodySr = bodyTransform.GetComponent<SpriteRenderer>();
                if (bodySr != null)
                {
                    bodySr.color = team == Team.Player
                        ? new Color(0.92f, 0.98f, 1f, 1f)
                        : new Color(1f, 0.88f, 0.90f, 1f);
                }
            }

            // Flip turret default facing (Player faces up, AI faces down)
            Transform turretTransform = instance.transform.Find("IntactVisuals/TurretCoil");
            if (turretTransform != null)
            {
                turretTransform.localRotation = Quaternion.Euler(0f, 0f, team == Team.Player ? 0f : 180f);
            }

            // Color the health bar fill immediately in Edit Mode for clear preview
            Transform fillTransform = instance.transform.Find("HealthBar/Fill");
            if (fillTransform != null)
            {
                SpriteRenderer fillSr = fillTransform.GetComponent<SpriteRenderer>();
                if (fillSr != null)
                {
                    fillSr.color = team == Team.Player
                        ? SteampunkArtGenerator.PlayerAether
                        : SteampunkArtGenerator.AiCrimson;
                }
            }

            return building;
        }

        private static void BuildBattleHUD(Building playerFortress, Building aiFortress)
        {
            Canvas canvas = CreateScreenCanvas("BattleHUDCanvas");
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Top HUD Bar (Height 128px on 1080x1920 — strictly above arena!)
            GameObject topBar = CreateUIPanel("TopBar", canvas.transform, "UI_BrassPanel.png",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -64f), new Vector2(0f, 128f), Color.white);

            Text playerHpText = CreateUIText("PlayerFortressHPText", topBar.transform, "Фортеця: 3000/3000",
                uiFont, 26, FontStyle.Bold, SteampunkArtGenerator.PlayerAetherGlow,
                new Vector2(-340f, 22f), new Vector2(360f, 40f));

            Text aiHpText = CreateUIText("AIFortressHPText", topBar.transform, "Ворог: 3000/3000",
                uiFont, 26, FontStyle.Bold, new Color(1f, 0.55f, 0.58f, 1f),
                new Vector2(-340f, -24f), new Vector2(360f, 40f));

            Text timerText = CreateUIText("MatchTimerText", topBar.transform, "04:00",
                uiFont, 48, FontStyle.Bold, SteampunkArtGenerator.BrassGold,
                new Vector2(40f, 0f), new Vector2(210f, 70f));

            Button menuBtn = CreateUIButton("MenuButton", topBar.transform, "MENU", uiFont, 28,
                new Vector2(420f, 0f), new Vector2(180f, 74f), Color.white, Color.white);

            // Bottom HUD Bar (Height 324px on 1080x1920 — strictly below arena!)
            GameObject bottomBar = CreateUIPanel("BottomBar", canvas.transform, "UI_BrassPanel.png",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 162f), new Vector2(0f, 324f), Color.white);

            // 4 Card Slot placeholders in top row of BottomBar
            string[] previewCards = { "Слот 1", "Слот 2", "Слот 3", "Слот 4" };
            for (int i = 0; i < 4; i++)
            {
                float slotX = -367.5f + i * 245f;
                GameObject cardSlot = CreateUIPanel($"CardSlot_{i + 1}", bottomBar.transform, "UI_CardFrame.png",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(slotX, 42f), new Vector2(220f, 186f), Color.white);

                CreateUIText("CardTitle", cardSlot.transform, previewCards[i], uiFont, 28, FontStyle.Bold,
                    SteampunkArtGenerator.BrassGold, new Vector2(0f, 0f), new Vector2(190f, 46f));
            }

            // Full-width Energy Gauge bar at the bottom of BottomBar
            GameObject energyBox = CreateUIPanel("EnergyBox", bottomBar.transform, "UI_BrassPanel.png",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -104f), new Vector2(960f, 74f),
                new Color(0.95f, 0.95f, 1f, 1f));

            // Energy fill bar preview (50% = 5/10)
            GameObject energyFill = new GameObject("EnergyFill");
            energyFill.transform.SetParent(energyBox.transform, false);
            RectTransform efRt = energyFill.AddComponent<RectTransform>();
            efRt.anchorMin = new Vector2(0f, 0f);
            efRt.anchorMax = new Vector2(0.5f, 1f);
            efRt.offsetMin = new Vector2(12f, 12f);
            efRt.offsetMax = new Vector2(0f, -12f);
            Image efImg = energyFill.AddComponent<Image>();
            efImg.sprite = SteampunkArtGenerator.LoadSprite("SolidWhite.png");
            efImg.color = new Color(SteampunkArtGenerator.PlayerAether.r, SteampunkArtGenerator.PlayerAether.g, SteampunkArtGenerator.PlayerAether.b, 0.72f);

            Text energyText = CreateUIText("EnergyValueText", energyBox.transform, "ЕФІР: 5 / 10", uiFont, 34, FontStyle.Bold,
                Color.white, new Vector2(0f, 0f), new Vector2(400f, 52f));

            BattleHUDController hud = canvas.gameObject.AddComponent<BattleHUDController>();
            SetSerializedField(hud, "mainMenuSceneName", "MainMenu");
            SetSerializedField(hud, "menuButton", menuBtn);
            SetSerializedField(hud, "playerMainFortress", playerFortress);
            SetSerializedField(hud, "aiMainFortress", aiFortress);
            SetSerializedField(hud, "timerText", timerText);
            SetSerializedField(hud, "playerFortressHpText", playerHpText);
            SetSerializedField(hud, "aiFortressHpText", aiHpText);
            SetSerializedField(hud, "energyText", energyText);
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(BattleArenaScenePath, true)
            };
        }

        private static void CaptureSceneScreenshot(string scenePath, string outputPngPath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Camera cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError($"[ArcaneTowers] No MainCamera found in {scenePath}");
                return;
            }

            // Temporarily switch Canvas to ScreenSpaceCamera so Camera.Render captures both 2D world and uGUI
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

            int width = 1080;
            int height = 1920;
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = null;
            RenderTexture.active = prevActive;
            Object.DestroyImmediate(rt);

            File.WriteAllBytes(outputPngPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            // Restore Overlay mode (without dirtying saved scene)
            for (int i = 0; i < canvases.Length; i++)
            {
                canvases[i].renderMode = prevModes[i];
            }

            Debug.Log($"[ArcaneTowers] Captured screenshot: {outputPngPath}");
        }

        private static void CreateGlobalLight2D()
        {
            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
            light.color = Color.white;
        }

        private static Camera CreateMainCamera(Vector3 position, float orthoSize, Color bgColor)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = position;

            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.backgroundColor = bgColor;
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();
            return cam;
        }

        private static void CreateEventSystem()
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private static Canvas CreateScreenCanvas(string name)
        {
            GameObject canvasGo = new GameObject(name);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static Material CreateOrLoadSpriteUnlitMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(SpriteUnlitMaterialPath);
            if (mat != null)
            {
                return mat;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, SpriteUnlitMaterialPath);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static GameObject CreateSpriteObject(
            string name, Transform parent, string spriteFile,
            Vector3 pos, Vector3 scale, Color tint, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SteampunkArtGenerator.LoadSprite(spriteFile);
            sr.sharedMaterial = sharedSpriteMaterial;
            sr.color = tint;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static GameObject CreateTiledSprite(
            string name, Transform parent, string spriteFile,
            Vector3 pos, Vector2 size, Color tint, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SteampunkArtGenerator.LoadSprite(spriteFile);
            sr.sharedMaterial = sharedSpriteMaterial;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = tint;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static GameObject CreateUIPanel(
            string name, Transform parent, string spriteFile,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Color tint)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Image img = go.AddComponent<Image>();
            img.sprite = SteampunkArtGenerator.LoadSprite(spriteFile);
            img.type = Image.Type.Sliced;
            img.color = tint;
            return go;
        }

        private static Text CreateUIText(
            string name, Transform parent, string content, Font font, int fontSize, FontStyle style,
            Color color, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Text txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static Button CreateUIButton(
            string name, Transform parent, string label, Font font, int fontSize,
            Vector2 anchoredPos, Vector2 sizeDelta, Color bgTint, Color textColor,
            string spriteFile = "UI_BrassButton.png")
        {
            GameObject go = CreateUIPanel(name, parent, spriteFile,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, sizeDelta, bgTint);

            Button btn = go.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            btn.colors = colors;

            CreateUIText("Label", go.transform, label, font, fontSize, FontStyle.Bold, textColor, Vector2.zero, sizeDelta);
            return btn;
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
                case float f:
                    prop.floatValue = f;
                    break;
                case int i:
                    prop.intValue = i;
                    break;
                case string s:
                    prop.stringValue = s;
                    break;
                case bool b:
                    prop.boolValue = b;
                    break;
                case System.Enum e:
                    prop.intValue = System.Convert.ToInt32(e);
                    break;
                case Object obj:
                    prop.objectReferenceValue = obj;
                    break;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }
}
