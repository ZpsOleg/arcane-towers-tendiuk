using System.IO;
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
    /// Original Arcane Steampunk V2 Full HD (1920x1080) Upgrade:
    /// 1. Distinct original MainMenu (centered crest + bottom horizontal brass command bar + rotating gears + ambient embers).
    /// 2. Distinct original 3-Column BattleArena (Left Telemetry & Queue Rail | Center Warm Bronze-Steampunk Arena | Right Card & Energy Deck Console).
    /// 3. Full-body 2.5D animated Unit Prefabs (NO circles! 4 Walk frames + 3 Attack frames via UnitSpriteAnimator).
    /// 4. Rich Map Ambient ParticleSystems (chasm mist, arcane sparks, crimson embers, cobalt lanterns, steam vents)
    ///    + Building damaged smoke + Projectile glowing TrailRenderers + Multi-layer Fireball/Heal/Destruction/Spawn VFX!
    /// </summary>
    public static class OriginalSteampunkV2Builder
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string BattleArenaScenePath = "Assets/Scenes/BattleArena.unity";
        private const string SpriteUnlitMaterialPath = "Assets/Art/Materials/SteampunkSpriteUnlit.mat";
        private const string SparkParticleMatPath = "Assets/Art/Materials/SteampunkParticleSpark.mat";
        private const string HealParticleMatPath = "Assets/Art/Materials/SteampunkParticleHeal.mat";
        private const string SmokeParticleMatPath = "Assets/Art/Materials/SteampunkParticleSmoke.mat";

        [MenuItem("Arcane Towers/Build Original Steampunk V2 (Full-Body Anims, 3-Col HUD, Particles)")]
        public static void BuildAll()
        {
            SteampunkUnitAnimatorArtGenerator.GenerateAllAnimatedUnitSprites();

            Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteUnlitMaterialPath);
            Material sparkMat = LoadOrCreateParticleMat(SparkParticleMatPath, "SoftSpark.png", true);
            Material healMat = LoadOrCreateParticleMat(HealParticleMatPath, "HealCrossParticle.png", true);
            Material smokeMat = LoadOrCreateParticleMat(SmokeParticleMatPath, "SmokePuff.png", false);

            // 1. Upgrade Projectile with glowing energy TrailRenderer
            UpgradeProjectileTrail(sparkMat);

            // 2. Upgrade all 4 Unit Prefabs to FULL-BODY animated characters (4 Walk + 3 Attack frames, NO circles!)
            UpgradeUnitToFullBodyAnimated("Assets/Prefabs/Units/Warrior.prefab", "Warrior", 1.18f, false, spriteMat);
            UpgradeUnitToFullBodyAnimated("Assets/Prefabs/Units/Archer.prefab", "Archer", 1.12f, false, spriteMat);
            UpgradeUnitToFullBodyAnimated("Assets/Prefabs/Units/Golem.prefab", "Golem", 1.48f, false, spriteMat);
            UpgradeUnitToFullBodyAnimated("Assets/Prefabs/Units/Drone.prefab", "Drone", 1.16f, true, spriteMat);

            // 3. Upgrade VFX Prefabs with rich multi-layer ParticleSystems (flames + sparks + smoke / healing crosses + sparkles)
            UpgradeMultiLayerVFXPrefabs(spriteMat, sparkMat, healMat, smokeMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 4. Build Original MainMenu & Original 3-Column Full HD BattleArena with rich Map Particles
            BuildOriginalMainMenu(spriteMat, sparkMat);
            BuildOriginal3ColumnBattleArena(spriteMat, sparkMat, smokeMat);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(BattleArenaScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArcaneTowers] Original Steampunk V2 (Animated Units, 3-Column HUD, Rich Particles) built successfully.");
        }

        public static void BuildAllAndCaptureScreenshots()
        {
            BuildAll();

            string screenshotDir = Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
                ".gemini", "antigravity", "brain", "7973ae6b-9d1a-4b96-a68c-4b7936c0a8f1");
            Directory.CreateDirectory(screenshotDir);

            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            RenderFullHDScreenshot(Path.Combine(screenshotDir, "v2_main_menu.png"));

            CaptureBattleActionPreview(Path.Combine(screenshotDir, "v2_battle_arena.png"));
        }

        // ==================== PROJECTILE TRAIL & UNIT ANIMATED PREFABS ====================

        private static void UpgradeProjectileTrail(Material sparkMat)
        {
            string path = "Assets/Prefabs/Projectiles/AetherBolt.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);

            TrailRenderer tr = root.GetComponent<TrailRenderer>();
            if (tr == null) tr = root.AddComponent<TrailRenderer>();
            tr.time = 0.18f;
            tr.startWidth = 0.22f;
            tr.endWidth = 0.02f;
            tr.sharedMaterial = sparkMat;
            tr.sortingOrder = 24;
            tr.numCornerVertices = 2;

            Projectile proj = root.GetComponent<Projectile>();
            SetSerializedField(proj, "trailRenderer", tr);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void UpgradeUnitToFullBodyAnimated(string prefabPath, string prefix, float scale, bool isAir, Material spriteMat)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);

            Sprite[] walkFrames = SteampunkUnitAnimatorArtGenerator.LoadFrames(prefix, "Walk", 4);
            Sprite[] attackFrames = SteampunkUnitAnimatorArtGenerator.LoadFrames(prefix, "Attack", 3);

            // Replace outer circle with flat elliptical ground marker under feet (readable team indicator without circle-token look!)
            Transform accentTf = root.transform.Find("VisualRoot/TeamAccent");
            if (accentTf != null)
            {
                accentTf.localPosition = new Vector3(0f, isAir ? -0.42f : -0.34f, 0f);
                accentTf.localScale = new Vector3(scale * 0.68f, scale * 0.26f, 1f);
                SpriteRenderer accentSr = accentTf.GetComponent<SpriteRenderer>();
                accentSr.sprite = SteampunkArtGenerator.LoadSprite("TeamRing.png");
                accentSr.sharedMaterial = spriteMat;
                accentSr.sortingOrder = isAir ? 18 : 14;
            }

            Transform shadowTf = root.transform.Find("Shadow");
            if (shadowTf != null)
            {
                shadowTf.localPosition = new Vector3(0f, isAir ? -0.52f : -0.36f, 0f);
                shadowTf.localScale = new Vector3(scale * 0.72f, scale * 0.30f, 1f);
            }

            Transform bodyTf = root.transform.Find("VisualRoot/Body");
            SpriteRenderer bodySr = null;
            if (bodyTf != null)
            {
                // Remove old separate DroneRotor children because Drone's animated frames already include animated propellers & wings!
                for (int i = bodyTf.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(bodyTf.GetChild(i).gameObject);
                }

                bodyTf.localScale = Vector3.one * scale;
                bodyTf.localPosition = Vector3.zero;
                bodySr = bodyTf.GetComponent<SpriteRenderer>();
                bodySr.sprite = walkFrames[0];
                bodySr.sharedMaterial = spriteMat;
                bodySr.color = Color.white;
                bodySr.sortingOrder = isAir ? 22 : 16;
            }

            // Attach & wire UnitSpriteAnimator (4 Walk frames + 3 Attack frames editable in Inspector!)
            UnitSpriteAnimator anim = root.GetComponent<UnitSpriteAnimator>();
            if (anim == null) anim = root.AddComponent<UnitSpriteAnimator>();

            SerializedObject animSo = new SerializedObject(anim);
            animSo.FindProperty("targetRenderer").objectReferenceValue = bodySr;
            SetObjectArray(animSo, "walkFrames", walkFrames);
            SetObjectArray(animSo, "attackFrames", attackFrames);
            animSo.FindProperty("walkFps").floatValue = isAir ? 10f : (prefix == "Golem" ? 5.5f : 7.5f);
            animSo.FindProperty("attackFps").floatValue = prefix == "Golem" ? 8f : 11f;
            animSo.ApplyModifiedPropertiesWithoutUndo();

            Unit unit = root.GetComponent<Unit>();
            SetSerializedField(unit, "spriteAnimator", anim);

            Transform hpBar = root.transform.Find("HealthBar");
            if (hpBar != null)
            {
                hpBar.localPosition = new Vector3(0f, scale * 0.62f + (isAir ? 0.16f : 0.08f), 0f);
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ==================== MULTI-LAYER EXPLOSION & SPELL VFX PREFABS ====================

        private static void UpgradeMultiLayerVFXPrefabs(Material spriteMat, Material sparkMat, Material healMat, Material smokeMat)
        {
            // 1. SpawnVFX: Expanding ring + glowing flash + rising team-colored spark pillar
            BuildMultiLayerVFX("Assets/Prefabs/VFX/SpawnVFX.prefab", "SpawnVFX", spriteMat, true, 0.60f, 0.30f, 1.45f,
                new[]
                {
                    CreateLayerCfg("AetherSparks", sparkMat, 22, 0.65f, 1.2f, 2.8f, 0.14f, 0.24f, 0.35f, Color.white, Color.white, 0f, 29),
                    CreateLayerCfg("SteamPuff", smokeMat, 8, 0.70f, 0.5f, 1.2f, 0.35f, 0.55f, 0.30f, new Color(0.85f, 0.92f, 1f, 0.45f), new Color(0.6f, 0.75f, 0.85f, 0f), -0.15f, 27)
                });

            // 2. HitVFX: Crisp impact flash + 16 radial metallic/energy sparks
            BuildMultiLayerVFX("Assets/Prefabs/VFX/HitVFX.prefab", "HitVFX", spriteMat, true, 0.32f, 0.15f, 0.72f,
                new[]
                {
                    CreateLayerCfg("ImpactSparks", sparkMat, 16, 0.38f, 1.6f, 3.8f, 0.10f, 0.20f, 0.12f, Color.white, new Color(1f, 0.78f, 0.3f, 0f), 0.15f, 29)
                });

            // 3. DestroyVFX (Fireball explosion & Building destruction!): Blazing flash + 42 fiery embers + 24 dark smoke plumes!
            BuildMultiLayerVFX("Assets/Prefabs/VFX/DestroyVFX.prefab", "DestroyVFX", spriteMat, false, 0.82f, 0.55f, 2.65f,
                new[]
                {
                    CreateLayerCfg("FireballCore", sparkMat, 28, 0.65f, 1.4f, 4.2f, 0.26f, 0.52f, 0.45f, new Color(1f, 0.92f, 0.55f, 1f), new Color(0.95f, 0.22f, 0.05f, 0f), -0.1f, 30),
                    CreateLayerCfg("FlyingEmbers", sparkMat, 36, 0.95f, 2.2f, 5.5f, 0.10f, 0.20f, 0.35f, new Color(1f, 0.78f, 0.28f, 1f), new Color(0.9f, 0.15f, 0.04f, 0f), 0.4f, 31),
                    CreateLayerCfg("ExplosionSmoke", smokeMat, 22, 1.15f, 0.7f, 2.4f, 0.55f, 1.05f, 0.55f, new Color(0.22f, 0.18f, 0.20f, 0.72f), new Color(0.08f, 0.08f, 0.10f, 0f), -0.25f, 28)
                });

            // 4. HealBurstVFX: Luminous emerald-mint ring + 24 rising healing crosses + 30 turquoise-gold sparkles!
            BuildMultiLayerVFX("Assets/Prefabs/VFX/HealBurstVFX.prefab", "HealBurstVFX", spriteMat, false, 0.95f, 0.55f, 2.15f,
                new[]
                {
                    CreateLayerCfg("HealCrosses", healMat, 24, 1.05f, 0.8f, 1.8f, 0.20f, 0.34f, 1.15f, new Color(0.55f, 1f, 0.82f, 1f), new Color(0.25f, 0.95f, 0.72f, 0f), -0.45f, 30),
                    CreateLayerCfg("HealSparkles", sparkMat, 30, 0.90f, 0.6f, 2.1f, 0.12f, 0.22f, 1.35f, new Color(0.85f, 1f, 0.75f, 0.95f), new Color(0.15f, 0.9f, 0.85f, 0f), -0.35f, 29)
                });
        }

        private struct ParticleLayerConfig
        {
            public string Name;
            public Material Mat;
            public int Count;
            public float Lifetime;
            public float MinSpeed;
            public float MaxSpeed;
            public float MinSize;
            public float MaxSize;
            public float ShapeRadius;
            public Color StartCol;
            public Color EndCol;
            public float Gravity;
            public int SortOrder;
        }

        private static ParticleLayerConfig CreateLayerCfg(
            string name, Material mat, int count, float life, float minSpd, float maxSpd,
            float minSz, float maxSz, float radius, Color c0, Color c1, float grav, int sort)
        {
            return new ParticleLayerConfig
            {
                Name = name, Mat = mat, Count = count, Lifetime = life,
                MinSpeed = minSpd, MaxSpeed = maxSpd, MinSize = minSz, MaxSize = maxSz,
                ShapeRadius = radius, StartCol = c0, EndCol = c1, Gravity = grav, SortOrder = sort
            };
        }

        private static void BuildMultiLayerVFX(
            string path, string name, Material spriteMat, bool tintFirst,
            float duration, float startScale, float endScale, ParticleLayerConfig[] layers)
        {
            GameObject root = new GameObject(name);

            GameObject ringGo = new GameObject("Ring");
            ringGo.transform.SetParent(root.transform, false);
            SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = SteampunkArtGenerator.LoadSprite("SpellAreaRing.png");
            ringSr.sharedMaterial = spriteMat;
            ringSr.sortingOrder = 27;

            GameObject flashGo = new GameObject("Flash");
            flashGo.transform.SetParent(root.transform, false);
            SpriteRenderer flashSr = flashGo.AddComponent<SpriteRenderer>();
            flashSr.sprite = SteampunkArtGenerator.LoadSprite("SoftSpark.png");
            flashSr.sharedMaterial = spriteMat;
            flashSr.sortingOrder = 28;

            ParticleSystem[] psArr = new ParticleSystem[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                ParticleLayerConfig cfg = layers[i];
                GameObject pGo = new GameObject(cfg.Name);
                pGo.transform.SetParent(root.transform, false);
                ParticleSystem ps = pGo.AddComponent<ParticleSystem>();

                ParticleSystem.MainModule main = ps.main;
                main.duration = cfg.Lifetime;
                main.loop = false;
                main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(cfg.Lifetime * 0.65f, cfg.Lifetime);
                main.startSpeed = new ParticleSystem.MinMaxCurve(cfg.MinSpeed, cfg.MaxSpeed);
                main.startSize = new ParticleSystem.MinMaxCurve(cfg.MinSize, cfg.MaxSize);
                main.startColor = cfg.StartCol;
                main.gravityModifier = cfg.Gravity;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                ParticleSystem.EmissionModule em = ps.emission;
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)cfg.Count) });

                ParticleSystem.ShapeModule sh = ps.shape;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = cfg.ShapeRadius;

                ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(cfg.StartCol, 0f), new GradientColorKey(cfg.EndCol, 1f) },
                    new[] { new GradientAlphaKey(cfg.StartCol.a, 0f), new GradientAlphaKey(cfg.StartCol.a * 0.7f, 0.55f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                ParticleSystem.SizeOverLifetimeModule sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.35f));

                ParticleSystemRenderer psr = pGo.GetComponent<ParticleSystemRenderer>();
                psr.sharedMaterial = cfg.Mat;
                psr.sortingOrder = cfg.SortOrder;

                psArr[i] = ps;
            }

            BurstVFX vfx = root.AddComponent<BurstVFX>();
            SerializedObject so = new SerializedObject(vfx);
            so.FindProperty("ringRenderer").objectReferenceValue = ringSr;
            so.FindProperty("flashRenderer").objectReferenceValue = flashSr;
            SetObjectArray(so, "particleLayers", psArr);
            so.FindProperty("tintFirstParticleLayer").boolValue = tintFirst;
            so.FindProperty("duration").floatValue = duration;
            so.FindProperty("startScale").floatValue = startScale;
            so.FindProperty("endScale").floatValue = endScale;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        // ==================== ORIGINAL MAIN MENU (DISTINCT FROM REFERENCE!) ====================

        private static void BuildOriginalMainMenu(Material spriteMat, Material sparkMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateMainCamera(new Vector3(0f, 0f, -10f), 5.4f, SteampunkArtGenerator.SlateDeep);
            CreateGlobalLight2D();
            CreateEventSystem();
            CreateAudioManager();

            // World-space Steampunk Key Art (horizontally mirrored + warm golden tint for distinct composition!)
            GameObject worldBg = new GameObject("MenuWorldArt");
            SpriteRenderer bgSr = worldBg.AddComponent<SpriteRenderer>();
            bgSr.sprite = IllustratedArtProcessor.Load("MainMenu_KeyArt.png");
            bgSr.sharedMaterial = spriteMat;
            bgSr.flipX = true;
            bgSr.color = new Color(1.0f, 0.94f, 0.86f, 1f);
            bgSr.sortingOrder = -20;
            if (bgSr.sprite != null)
            {
                Vector2 sz = bgSr.sprite.bounds.size;
                worldBg.transform.localScale = new Vector3(19.2f / sz.x, 10.8f / sz.y, 1f);
            }

            // Continuous drifting golden embers & cyan aether motes in MainMenu!
            CreateAmbientBoxEmitter("MenuEmbers", null, new Vector3(0f, -5.5f, 0f), new Vector3(18f, 1f, 0f),
                sparkMat, 14f, 5.5f, 0.55f, 1.35f, 0.08f, 0.18f,
                new Color(1f, 0.78f, 0.35f, 0.85f), new Color(0.15f, 0.85f, 1f, 0f), -0.08f, -10);

            // Original Centered-Crest + Bottom Horizontal Command Bar UI (completely distinct from image2.png!)
            Canvas canvas = CreateFullHDCanvas("MainMenuCanvas");
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Top-center grand Brass Title Crest
            GameObject titleBox = new GameObject("TopCrestPanel");
            titleBox.transform.SetParent(canvas.transform, false);
            RectTransform tbRt = titleBox.AddComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0.5f, 1f);
            tbRt.anchorMax = new Vector2(0.5f, 1f);
            tbRt.anchoredPosition = new Vector2(0f, -140f);
            tbRt.sizeDelta = new Vector2(900f, 195f);
            Image tbImg = titleBox.AddComponent<Image>();
            tbImg.sprite = SteampunkArtGenerator.LoadSprite("UI_BrassPanel.png");
            tbImg.type = Image.Type.Sliced;
            tbImg.color = new Color(1f, 1f, 1f, 0.88f);

            CreateText("TitleMain", titleBox.transform, "ARCANE TOWERS", uiFont, 78, FontStyle.Bold,
                SteampunkArtGenerator.BrassHighlight, new Vector2(0f, 26f), new Vector2(840f, 92f));
            CreateText("TitleSub", titleBox.transform, "ГОДИННИКОВИЙ ЕФІР  •  НЕБЕСНА ЦИТАДЕЛЬ", uiFont, 24, FontStyle.Bold,
                SteampunkArtGenerator.PlayerAetherGlow, new Vector2(0f, -44f), new Vector2(780f, 40f));

            // Top-right compact audio pills
            Button musicBtn = CreateMenuButton("MusicToggleButton", canvas.transform, "Музика: УВІМК", uiFont, 19,
                new Vector2(815f, 492f), new Vector2(215f, 46f), "UI_BrassButton.png", SteampunkArtGenerator.BrassHighlight);
            Button sfxBtn = CreateMenuButton("SfxToggleButton", canvas.transform, "Звуки: УВІМК", uiFont, 19,
                new Vector2(815f, 436f), new Vector2(215f, 46f), "UI_BrassButton.png", SteampunkArtGenerator.BrassHighlight);

            // Bottom-center horizontal Brass Command Console (original composition!)
            GameObject bottomConsole = new GameObject("BottomCommandConsole");
            bottomConsole.transform.SetParent(canvas.transform, false);
            RectTransform bcRt = bottomConsole.AddComponent<RectTransform>();
            bcRt.anchorMin = new Vector2(0.5f, 0f);
            bcRt.anchorMax = new Vector2(0.5f, 0f);
            bcRt.anchoredPosition = new Vector2(0f, 128f);
            bcRt.sizeDelta = new Vector2(1060f, 146f);
            Image bcImg = bottomConsole.AddComponent<Image>();
            bcImg.sprite = SteampunkArtGenerator.LoadSprite("UI_BrassPanel.png");
            bcImg.type = Image.Type.Sliced;
            bcImg.color = new Color(1f, 1f, 1f, 0.92f);

            Button howBtn = CreateMenuButton("HowToPlayButton", bottomConsole.transform, "ЯК ГРАТИ", uiFont, 26,
                new Vector2(-345f, 0f), new Vector2(250f, 72f), "UI_BrassButton.png", SteampunkArtGenerator.BrassHighlight);
            Button startBtn = CreateMenuButton("StartBattleButton", bottomConsole.transform, "ДО БОЮ", uiFont, 40,
                new Vector2(0f, 0f), new Vector2(380f, 92f), "UI_BrassButton_Primary.png", Color.white);
            Button quitBtn = CreateMenuButton("QuitButton", bottomConsole.transform, "ВИЙТИ", uiFont, 26,
                new Vector2(345f, 0f), new Vector2(250f, 72f), "UI_BrassButton.png", new Color(0.88f, 0.90f, 0.95f, 1f));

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

        // ==================== ORIGINAL 3-COLUMN FULL HD BATTLE ARENA ====================

        private static void BuildOriginal3ColumnBattleArena(Material spriteMat, Material sparkMat, Material smokeMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 3-Column 1920x1080 math:
            // Left Panel: 310px (3.44u) | Center Arena: 1120px (12.44u, X in [-6.22, +6.22]) | Right Panel: 490px (5.44u)
            // Camera center X = +1.00f, orthoSize = 6.0f => exact symmetric center arena!
            Camera cam = CreateMainCamera(new Vector3(1.00f, 0f, -10f), 6.0f, SteampunkArtGenerator.SlateDeep);
            CreateGlobalLight2D();
            CreateEventSystem();
            CreateAudioManager();

            // 1. Center Arena Map (warm bronze-brass Steampunk sky-platform tint — visually distinct from dark grey!)
            GameObject arenaRoot = new GameObject("Arena");

            GameObject mapGo = new GameObject("BattleArena_Map");
            mapGo.transform.SetParent(arenaRoot.transform, false);
            SpriteRenderer mapSr = mapGo.AddComponent<SpriteRenderer>();
            mapSr.sprite = IllustratedArtProcessor.Load("BattleArena_Map.png");
            mapSr.sharedMaterial = spriteMat;
            mapSr.color = new Color(1.0f, 0.92f, 0.82f, 1f); // Warm sunlit bronze-sandstone steampunk tone!
            mapSr.sortingOrder = -15;
            if (mapSr.sprite != null)
            {
                Vector2 nativeSize = mapSr.sprite.bounds.size;
                mapGo.transform.localScale = new Vector3(12.48f / nativeSize.x, 12.02f / nativeSize.y, 1f);
            }

            // Giant rotating brass clockwork gears turning visibly inside the central chasm!
            CreateAmbientGear("ChasmGear_Center", arenaRoot.transform, new Vector3(0f, 0f, 0f), 1.05f, 12f,
                new Color(1f, 0.82f, 0.42f, 0.34f), -13, spriteMat);
            CreateAmbientGear("ChasmGear_Left", arenaRoot.transform, new Vector3(-1.35f, 0.05f, 0f), 0.68f, -18f,
                new Color(0.18f, 0.86f, 1f, 0.28f), -13, spriteMat);
            CreateAmbientGear("ChasmGear_Right", arenaRoot.transform, new Vector3(1.35f, -0.05f, 0f), 0.68f, -18f,
                new Color(0.18f, 0.86f, 1f, 0.28f), -13, spriteMat);

            // 2. Rich Map Ambient ParticleSystems!
            BuildMapAmbientParticles(arenaRoot.transform, sparkMat, smokeMat);

            // 3. Two Lanes aligned to bridges at X = ±3.12 (exact 25% & 75% of 12.48 width!)
            GameObject lanesRoot = new GameObject("Lanes");
            lanesRoot.transform.SetParent(arenaRoot.transform, false);
            LaneWaypoints leftLane = CreateLane(lanesRoot.transform, LaneId.Left, -3.12f, spriteMat);
            LaneWaypoints rightLane = CreateLane(lanesRoot.transform, LaneId.Right, 3.12f, spriteMat);

            // 4. 6 Illustrated 2.5D Buildings with Damaged Smoke & Numeric HP Bars!
            GameObject buildingsRoot = new GameObject("Buildings");
            GameObject fortressPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Buildings/MainFortress.prefab");
            GameObject towerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Buildings/DefenseTower.prefab");

            Building playerFortress = PlaceIllustratedBuilding(
                fortressPrefab, buildingsRoot.transform, "Player_MainFortress",
                Team.Player, BuildingType.MainFortress, LaneId.Left, 3000f, 4.4f,
                new Vector3(0f, -3.65f, 0f), "Fortress_Player.png", 1.32f,
                new Vector3(0f, 1.30f, 0f), 2.0f, 0f, spriteMat, smokeMat);

            Building playerLeftTower = PlaceIllustratedBuilding(
                towerPrefab, buildingsRoot.transform, "Player_LeftTower",
                Team.Player, BuildingType.DefenseTower, LaneId.Left, 1500f, 3.45f,
                new Vector3(-3.12f, -3.25f, 0f), "Tower_Player.png", 1.12f,
                new Vector3(-1.72f, -0.05f, 0f), 1.52f, 0.72f, spriteMat, smokeMat);

            Building playerRightTower = PlaceIllustratedBuilding(
                towerPrefab, buildingsRoot.transform, "Player_RightTower",
                Team.Player, BuildingType.DefenseTower, LaneId.Right, 1500f, 3.45f,
                new Vector3(3.12f, -3.25f, 0f), "Tower_Player.png", 1.12f,
                new Vector3(1.72f, -0.05f, 0f), 1.52f, -0.72f, spriteMat, smokeMat);

            Building aiFortress = PlaceIllustratedBuilding(
                fortressPrefab, buildingsRoot.transform, "AI_MainFortress",
                Team.AI, BuildingType.MainFortress, LaneId.Left, 3000f, 4.4f,
                new Vector3(0f, 3.65f, 0f), "Fortress_AI.png", 1.32f,
                new Vector3(0f, -1.30f, 0f), 2.0f, 0f, spriteMat, smokeMat);

            Building aiLeftTower = PlaceIllustratedBuilding(
                towerPrefab, buildingsRoot.transform, "AI_LeftTower",
                Team.AI, BuildingType.DefenseTower, LaneId.Left, 1500f, 3.45f,
                new Vector3(-3.12f, 3.25f, 0f), "Tower_AI.png", 1.12f,
                new Vector3(-1.72f, 0.05f, 0f), 1.52f, 0.72f, spriteMat, smokeMat);

            Building aiRightTower = PlaceIllustratedBuilding(
                towerPrefab, buildingsRoot.transform, "AI_RightTower",
                Team.AI, BuildingType.DefenseTower, LaneId.Right, 1500f, 3.45f,
                new Vector3(3.12f, 3.25f, 0f), "Tower_AI.png", 1.12f,
                new Vector3(1.72f, 0.05f, 0f), 1.52f, -0.72f, spriteMat, smokeMat);

            // 5. Units container & Systems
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
            SetSerializedField(spawner, "arenaMinBounds", new Vector2(-5.9f, -5.6f));
            SetSerializedField(spawner, "arenaMaxBounds", new Vector2(5.9f, 5.6f));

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

            GameObject previewGo = new GameObject("PlacementPreview");
            SpriteRenderer previewSr = previewGo.AddComponent<SpriteRenderer>();
            previewSr.sprite = SteampunkArtGenerator.LoadSprite("SpellAreaRing.png");
            previewSr.sharedMaterial = spriteMat;
            previewSr.sortingOrder = 25;
            previewGo.SetActive(false);

            // 6. Original 3-Column Steampunk Command HUD (Left Telemetry Rail + Right Card Deck Console!)
            Canvas canvas = CreateFullHDCanvas("BattleHUDCanvas");
            BattleHUDController hud = BuildOriginal3ColumnHUD(canvas.transform, defaultDeck, playerFortress, aiFortress,
                playerEnergy, playerDeck, matchManager, out Text feedbackText, out ResultPanel resultPanel);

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

        private static void BuildMapAmbientParticles(Transform arenaParent, Material sparkMat, Material smokeMat)
        {
            GameObject root = new GameObject("AmbientParticles");
            root.transform.SetParent(arenaParent, false);

            // 1. Swirling Aether Mist across the central chasm
            CreateAmbientBoxEmitter("ChasmAetherMist", root.transform, new Vector3(0f, 0f, 0f), new Vector3(11.6f, 1.0f, 0f),
                smokeMat, 12f, 3.6f, 0.15f, 0.45f, 0.65f, 1.35f,
                new Color(0.15f, 0.78f, 0.92f, 0.22f), new Color(0.85f, 0.72f, 0.35f, 0f), -0.02f, -12);

            // 2. Luminous rising arcane motes along the central chasm
            CreateAmbientBoxEmitter("ChasmArcaneSparks", root.transform, new Vector3(0f, 0f, 0f), new Vector3(11.4f, 0.9f, 0f),
                sparkMat, 22f, 2.4f, 0.25f, 0.85f, 0.07f, 0.17f,
                new Color(0.55f, 0.95f, 1f, 0.90f), new Color(1f, 0.84f, 0.42f, 0f), -0.08f, -11);

            // 3. Top AI Crimson Brazier embers (4 emitters along top edge)
            float[] lampXs = { -4.1f, -2.0f, 2.0f, 4.1f };
            for (int i = 0; i < lampXs.Length; i++)
            {
                CreateAmbientBoxEmitter($"TopCrimsonBrazier_{i + 1}", root.transform, new Vector3(lampXs[i], 5.45f, 0f), new Vector3(0.35f, 0.2f, 0f),
                    sparkMat, 7f, 1.5f, 0.35f, 0.95f, 0.06f, 0.14f,
                    new Color(1f, 0.38f, 0.18f, 0.92f), new Color(0.95f, 0.12f, 0.12f, 0f), -0.15f, 8);

                CreateAmbientBoxEmitter($"BottomAetherLantern_{i + 1}", root.transform, new Vector3(lampXs[i], -5.45f, 0f), new Vector3(0.35f, 0.2f, 0f),
                    sparkMat, 7f, 1.6f, 0.30f, 0.85f, 0.06f, 0.14f,
                    new Color(0.35f, 0.92f, 1f, 0.92f), new Color(0f, 0.55f, 0.95f, 0f), -0.14f, 8);
            }

            // 4. Steampunk side pipe steam vents (left & right flanks)
            Vector3[] vents =
            {
                new Vector3(-5.6f, 1.4f, 0f), new Vector3(-5.6f, -1.4f, 0f),
                new Vector3(5.6f, 1.4f, 0f), new Vector3(5.6f, -1.4f, 0f)
            };
            for (int i = 0; i < vents.Length; i++)
            {
                CreateAmbientBoxEmitter($"SideSteamVent_{i + 1}", root.transform, vents[i], new Vector3(0.25f, 0.25f, 0f),
                    smokeMat, 4.5f, 2.2f, 0.25f, 0.65f, 0.35f, 0.78f,
                    new Color(0.92f, 0.86f, 0.76f, 0.24f), new Color(0.75f, 0.72f, 0.70f, 0f), -0.06f, 6);
            }
        }

        private static void CreateAmbientBoxEmitter(
            string name, Transform parent, Vector3 pos, Vector3 boxSize, Material mat,
            float rate, float lifetime, float minSpd, float maxSpd, float minSz, float maxSz,
            Color startCol, Color endCol, float gravity, int sortOrder)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpd, maxSpd);
            main.startSize = new ParticleSystem.MinMaxCurve(minSz, maxSz);
            main.startColor = startCol;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = rate;

            ParticleSystem.ShapeModule sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = boxSize;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(startCol, 0f), new GradientColorKey(endCol, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(startCol.a, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
            psr.sortingOrder = sortOrder;
        }

        private static BattleHUDController BuildOriginal3ColumnHUD(
            Transform canvasRoot, DeckConfig deck, Building playerFortress, Building aiFortress,
            EnergySystem playerEnergy, CardDeck playerDeck, MatchManager matchManager,
            out Text feedbackText, out ResultPanel resultPanel)
        {
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // ===== LEFT COLUMN (310 x 1080): Telemetry, Chronometer, Fortress Readouts, Queue, Controls =====
            GameObject leftPanel = new GameObject("LeftTelemetryPanel");
            leftPanel.transform.SetParent(canvasRoot, false);
            RectTransform lpRt = leftPanel.AddComponent<RectTransform>();
            lpRt.anchorMin = new Vector2(0f, 0f);
            lpRt.anchorMax = new Vector2(0f, 1f);
            lpRt.pivot = new Vector2(0f, 0.5f);
            lpRt.anchoredPosition = Vector2.zero;
            lpRt.sizeDelta = new Vector2(310f, 0f);
            leftPanel.AddComponent<Image>().sprite = IllustratedArtProcessor.Load("SidePanel_BG.png");

            CreateSeam(leftPanel.transform, true);

            CreateText("BrandTop", leftPanel.transform, "ARCANE\nTOWERS", uiFont, 30, FontStyle.Bold,
                SteampunkArtGenerator.BrassGold, new Vector2(0f, 466f), new Vector2(260f, 76f));

            // Brass Chronometer Box
            GameObject chronoBox = CreateSubPanel("ChronometerBox", leftPanel.transform, new Vector2(0f, 336f), new Vector2(246f, 128f));
            CreateText("ChronoLabel", chronoBox.transform, "ХРОНОМЕТР", uiFont, 17, FontStyle.Bold,
                SteampunkArtGenerator.BrassGold, new Vector2(0f, 40f), new Vector2(200f, 24f));
            Text timerText = CreateText("MatchTimerText", chronoBox.transform, "04:00", uiFont, 54, FontStyle.Bold,
                Color.white, new Vector2(0f, -6f), new Vector2(220f, 66f));
            Text doubleBadge = CreateText("DoubleEnergyBadge", chronoBox.transform, "x2 ЕФІР!", uiFont, 18, FontStyle.Bold,
                SteampunkArtGenerator.BrassHighlight, new Vector2(0f, -44f), new Vector2(180f, 24f));
            doubleBadge.gameObject.SetActive(false);

            // Live Fortress Integrity Box
            GameObject statusBox = CreateSubPanel("StatusBox", leftPanel.transform, new Vector2(0f, 176f), new Vector2(246f, 146f));
            CreateText("StatusTitle", statusBox.transform, "ЦИТАДЕЛІ", uiFont, 18, FontStyle.Bold,
                SteampunkArtGenerator.BrassGold, new Vector2(0f, 48f), new Vector2(210f, 26f));
            Text aiHpText = CreateText("AIFortressHPText", statusBox.transform, "Ворог: 3000/3000", uiFont, 20, FontStyle.Bold,
                new Color(1f, 0.56f, 0.58f, 1f), new Vector2(0f, 6f), new Vector2(226f, 34f));
            Text playerHpText = CreateText("PlayerFortressHPText", statusBox.transform, "Фортеця: 3000/3000", uiFont, 20, FontStyle.Bold,
                SteampunkArtGenerator.PlayerAetherGlow, new Vector2(0f, -36f), new Vector2(226f, 34f));

            // "ДАЛІ" Next 2 Queue Cards in Left Column!
            CreateText("NextTitle", leftPanel.transform, "ДАЛІ У ЧЕРЗІ", uiFont, 20, FontStyle.Bold,
                SteampunkArtGenerator.BrassGold, new Vector2(0f, 42f), new Vector2(240f, 32f));

            Image[] nextIcons = new Image[2];
            Text[] nextCosts = new Text[2];
            for (int i = 0; i < 2; i++)
            {
                CardData qCard = deck != null && deck.cards != null && (4 + i) < deck.cards.Length ? deck.cards[4 + i] : null;
                CreateMiniQueueCard(leftPanel.transform, i, new Vector2(0f, -46f - i * 134f), uiFont, qCard, out nextIcons[i], out nextCosts[i]);
            }

            // Mute & Menu buttons at bottom of Left Column
            Button muteBtn = CreateMenuButton("MuteButton", leftPanel.transform, "ЗВУК", uiFont, 22,
                new Vector2(0f, -382f), new Vector2(224f, 56f), "UI_BrassButton.png", SteampunkArtGenerator.BrassHighlight);
            Button menuBtn = CreateMenuButton("MenuButton", leftPanel.transform, "ГОЛОВНЕ МЕНЮ", uiFont, 20,
                new Vector2(0f, -452f), new Vector2(224f, 56f), "UI_BrassButton.png", Color.white);

            // ===== RIGHT COLUMN (490 x 1080): Aether Pressure Gauge + 2x2 Illustrated Deck Console =====
            GameObject rightPanel = new GameObject("RightDeckPanel");
            rightPanel.transform.SetParent(canvasRoot, false);
            RectTransform rpRt = rightPanel.AddComponent<RectTransform>();
            rpRt.anchorMin = new Vector2(1f, 0f);
            rpRt.anchorMax = new Vector2(1f, 1f);
            rpRt.pivot = new Vector2(1f, 0.5f);
            rpRt.anchoredPosition = Vector2.zero;
            rpRt.sizeDelta = new Vector2(490f, 0f);
            rightPanel.AddComponent<Image>().sprite = IllustratedArtProcessor.Load("SidePanel_BG.png");

            CreateSeam(rightPanel.transform, false);

            CreateText("DeckHeader", rightPanel.transform, "КОЛОДА ЕФІРУ", uiFont, 28, FontStyle.Bold,
                SteampunkArtGenerator.BrassGold, new Vector2(0f, 476f), new Vector2(420f, 40f));

            // 10-Segment Energy Pressure Gauge
            Text eLabel = CreateText("EnergyLabel", rightPanel.transform, "ЕНЕРГІЯ", uiFont, 21, FontStyle.Bold,
                SteampunkArtGenerator.PlayerAetherGlow, new Vector2(-118f, 412f), new Vector2(160f, 30f));
            eLabel.alignment = TextAnchor.MiddleLeft;
            Text energyText = CreateText("EnergyValueText", rightPanel.transform, "5 / 10", uiFont, 24, FontStyle.Bold,
                Color.white, new Vector2(118f, 412f), new Vector2(140f, 30f));
            energyText.alignment = TextAnchor.MiddleRight;

            Image[] energySegments = new Image[10];
            for (int i = 0; i < 10; i++)
            {
                GameObject segFrame = new GameObject($"EnergySeg_{i + 1}");
                segFrame.transform.SetParent(rightPanel.transform, false);
                RectTransform sfRt = segFrame.AddComponent<RectTransform>();
                sfRt.anchoredPosition = new Vector2(-180f + i * 40f, 372f);
                sfRt.sizeDelta = new Vector2(34f, 28f);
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

            // 2x2 Illustrated Cards (large & crisp, centered neatly inside RightDeckPanel!)
            CardView[] cardViews = new CardView[4];
            Vector2[] gridPos =
            {
                new Vector2(-110f, 168f),
                new Vector2(110f, 168f),
                new Vector2(-110f, -124f),
                new Vector2(110f, -124f)
            };
            for (int i = 0; i < 4; i++)
            {
                CardData card = deck != null && deck.cards != null && i < deck.cards.Length ? deck.cards[i] : null;
                cardViews[i] = CreateIllustratedCardSlot(rightPanel.transform, i, gridPos[i], uiFont, card);
            }

            // Tactical Legend / Controls box at bottom right
            GameObject hintBox = CreateSubPanel("HintBox", rightPanel.transform, new Vector2(0f, -384f), new Vector2(422f, 146f));
            CreateText("HintBody", hintBox.transform,
                "Клавіші 1–4 або клік — вибір карти\nПКМ / Esc — скасувати вибір\nВійська — на нижній половині\nЗаклинання — у будь-якій точці",
                uiFont, 19, FontStyle.Normal, new Color(0.90f, 0.93f, 0.97f, 1f), Vector2.zero, new Vector2(390f, 126f));

            // Center Arena feedback toast (centered over the 1120px middle viewport: x offset = -90px!)
            feedbackText = CreateText("FeedbackText", canvasRoot, "", uiFont, 28, FontStyle.Bold,
                SteampunkArtGenerator.BrassHighlight, new Vector2(-90f, -490f), new Vector2(820f, 48f));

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
            SetSerializedField(hud, "playerFortressHpText", playerHpText);
            SetSerializedField(hud, "aiFortressHpText", aiHpText);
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

        // ==================== BUILDING PLACEMENT + DAMAGED SMOKE ====================

        private static Building PlaceIllustratedBuilding(
            GameObject prefab, Transform parent, string name,
            Team team, BuildingType type, LaneId lane, float hp, float attackRange,
            Vector3 pos, string illustratedSpriteFile, float spriteScale,
            Vector3 hpBarLocalPos, float hpBarWidth, float calloutDirX,
            Material spriteMat, Material smokeMat)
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

            HideChild(inst.transform, "IntactVisuals/GearRing");
            HideChild(inst.transform, "IntactVisuals/TurretCoil");

            Transform coreTf = inst.transform.Find("IntactVisuals/ReactorCore");
            if (coreTf != null)
            {
                coreTf.localPosition = new Vector3(0f, type == BuildingType.MainFortress ? 0.56f : 0.72f, 0f);
                coreTf.localScale = Vector3.one * (type == BuildingType.MainFortress ? 0.62f : 0.42f);
                SpriteRenderer coreSr = coreTf.GetComponent<SpriteRenderer>();
                coreSr.color = team == Team.Player
                    ? new Color(0.10f, 0.85f, 1f, 0.45f)
                    : new Color(1f, 0.25f, 0.28f, 0.45f);
                coreSr.sortingOrder = 13;
            }

            Transform firePt = inst.transform.Find("FirePoint");
            if (firePt != null)
            {
                firePt.localPosition = new Vector3(0f, type == BuildingType.MainFortress ? 0.60f : 0.76f, 0f);
            }

            // Attach DamagedSmoke ParticleSystem (plays automatically when HP <= 55%!)
            GameObject smokeGo = new GameObject("DamagedSmoke");
            smokeGo.transform.SetParent(inst.transform, false);
            smokeGo.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            ParticleSystem ps = smokeGo.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startColor = new Color(0.18f, 0.16f, 0.18f, 0.65f);
            main.gravityModifier = -0.25f;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 8f;
            ParticleSystem.ShapeModule sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.45f;
            ParticleSystemRenderer psr = smokeGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = smokeMat;
            psr.sortingOrder = 17;

            SetSerializedField(building, "damagedSmokeParticles", ps);

            Transform hpBarTf = inst.transform.Find("HealthBar");
            if (hpBarTf != null)
            {
                hpBarTf.localPosition = hpBarLocalPos;
                UpgradeBuildingHealthBar(hpBarTf, hpBarWidth, hp, team, calloutDirX, spriteMat);
            }

            return building;
        }

        private static void UpgradeBuildingHealthBar(Transform barRoot, float width, float initialHp, Team team, float calloutDirX, Material spriteMat)
        {
            WorldHealthBar bar = barRoot.GetComponent<WorldHealthBar>();
            Color teamCol = team == Team.Player ? SteampunkArtGenerator.PlayerAether : SteampunkArtGenerator.AiCrimson;

            Transform border = barRoot.Find("Border");
            Transform bg = barRoot.Find("Background");
            Transform fill = barRoot.Find("Fill");
            if (border != null) border.localScale = new Vector3(width + 0.08f, 0.34f, 1f);
            if (bg != null) bg.localScale = new Vector3(width, 0.26f, 1f);
            if (fill != null)
            {
                fill.localScale = new Vector3(width, 0.26f, 1f);
                fill.GetComponent<SpriteRenderer>().color = teamCol;
            }

            if (Mathf.Abs(calloutDirX) > 0.1f)
            {
                GameObject line = new GameObject("CalloutLine");
                line.transform.SetParent(barRoot, false);
                line.transform.localPosition = new Vector3(calloutDirX * 1.15f, 0f, 0f);
                line.transform.localScale = new Vector3(0.45f, 0.035f, 1f);
                SpriteRenderer lsr = line.AddComponent<SpriteRenderer>();
                lsr.sprite = SteampunkArtGenerator.LoadSprite("SolidWhite.png");
                lsr.sharedMaterial = spriteMat;
                lsr.color = SteampunkArtGenerator.BrassGold;
                lsr.sortingOrder = 28;
            }

            GameObject numGo = new GameObject("HPText");
            numGo.transform.SetParent(barRoot, false);
            numGo.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            numGo.transform.localScale = Vector3.one * 0.043f;
            TextMesh tm = numGo.AddComponent<TextMesh>();
            tm.text = Mathf.RoundToInt(initialHp).ToString();
            tm.fontSize = 48;
            tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.white;
            numGo.GetComponent<MeshRenderer>().sortingOrder = 35;

            SetSerializedField(bar, "fullFillWidth", width);
            SetSerializedField(bar, "hpValueText", tm);
        }

        // ==================== SCREENSHOT SHOWCASE ====================

        private static void CaptureBattleActionPreview(string outputPath)
        {
            EditorSceneManager.OpenScene(BattleArenaScenePath, OpenSceneMode.Single);

            GameObject showcase = new GameObject("_TempV2ActionShowcase");

            // Show all 4 FULL-BODY animated warriors (including Walk & Attack poses!) + Fireball & Heal effects!
            SpawnAnimatedPreview("Assets/Prefabs/Units/Warrior.prefab", showcase.transform, new Vector3(-3.12f, -1.0f, 0f), SteampunkArtGenerator.PlayerAether, true, 1);
            SpawnAnimatedPreview("Assets/Prefabs/Units/Archer.prefab", showcase.transform, new Vector3(-2.15f, -1.95f, 0f), SteampunkArtGenerator.PlayerAether, false, 0);
            SpawnAnimatedPreview("Assets/Prefabs/Units/Golem.prefab", showcase.transform, new Vector3(3.12f, -0.45f, 0f), SteampunkArtGenerator.PlayerAether, true, 1);
            SpawnAnimatedPreview("Assets/Prefabs/Units/Drone.prefab", showcase.transform, new Vector3(2.05f, 0.85f, 0f), SteampunkArtGenerator.PlayerAether, false, 1);

            SpawnAnimatedPreview("Assets/Prefabs/Units/Warrior.prefab", showcase.transform, new Vector3(-3.12f, 1.15f, 0f), SteampunkArtGenerator.AiCrimson, false, 2);
            SpawnAnimatedPreview("Assets/Prefabs/Units/Golem.prefab", showcase.transform, new Vector3(3.12f, 1.55f, 0f), SteampunkArtGenerator.AiCrimson, false, 0);

            // Preview active Fireball & Heal rings on the arena
            GameObject spellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/SpellAreaVFX.prefab");
            if (spellPrefab != null)
            {
                GameObject fb = (GameObject)PrefabUtility.InstantiatePrefab(spellPrefab, showcase.transform);
                fb.transform.position = new Vector3(-3.12f, 1.15f, 0f);
                fb.GetComponent<SpellEffectVisual>().Initialize(2.0f, new Color(1f, 0.45f, 0.12f, 1f));

                GameObject hl = (GameObject)PrefabUtility.InstantiatePrefab(spellPrefab, showcase.transform);
                hl.transform.position = new Vector3(3.12f, -0.8f, 0f);
                hl.GetComponent<SpellEffectVisual>().Initialize(2.1f, new Color(0.32f, 0.96f, 0.72f, 1f));
            }

            // Simulate ambient particle systems so chasm mist, sparks, embers, and vents show live in the screenshot!
            foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>())
            {
                if (ps.main.playOnAwake)
                {
                    ps.Simulate(2.5f, true, true);
                }
            }

            RenderFullHDScreenshot(outputPath);
            Object.DestroyImmediate(showcase);
        }

        private static void SpawnAnimatedPreview(string prefabPath, Transform parent, Vector3 pos, Color teamCol, bool showAttackPose, int frameIdx)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = pos;

            UnitSpriteAnimator anim = inst.GetComponent<UnitSpriteAnimator>();
            SpriteRenderer bodySr = inst.transform.Find("VisualRoot/Body")?.GetComponent<SpriteRenderer>();
            if (anim != null && bodySr != null)
            {
                Sprite[] arr = showAttackPose ? anim.AttackFrames : anim.WalkFrames;
                if (arr != null && frameIdx < arr.Length && arr[frameIdx] != null)
                {
                    bodySr.sprite = arr[frameIdx];
                }
            }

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

            Debug.Log($"[ArcaneTowers] Captured V2 1920x1080 screenshot: {outputPath}");
        }

        // ==================== SHARED BUILDER HELPERS ====================

        private static Material LoadOrCreateParticleMat(string matPath, string spriteFile, bool additive)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SteampunkArtGenerator.OutputDir}/{spriteFile}");
            if (tex != null)
            {
                mat.mainTexture = tex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            }

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.renderQueue = 3000;
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateAmbientGear(string name, Transform parent, Vector3 pos, float scale, float speed, Color tint, int sort, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SteampunkArtGenerator.LoadSprite("FortressGearRing.png");
            sr.sharedMaterial = mat;
            sr.color = tint;
            sr.sortingOrder = sort;
            AmbientVisualAnimator anim = go.AddComponent<AmbientVisualAnimator>();
            SetSerializedField(anim, "rotationDegreesPerSecond", speed);
        }

        private static LaneWaypoints CreateLane(Transform parent, LaneId laneId, float laneX, Material spriteMat)
        {
            string laneName = laneId == LaneId.Left ? "LeftLane" : "RightLane";
            GameObject laneGo = new GameObject(laneName);
            laneGo.transform.SetParent(parent, false);

            BoxCollider2D playerZone = CreateSpawnZone($"{laneName}_PlayerSpawnZone", laneGo.transform,
                new Vector3(laneX, -1.75f, 0f), new Vector2(4.6f, 2.0f), new Color(0f, 0.78f, 0.94f, 0.06f), spriteMat);
            BoxCollider2D aiZone = CreateSpawnZone($"{laneName}_AISpawnZone", laneGo.transform,
                new Vector3(laneX, 1.75f, 0f), new Vector2(4.6f, 2.0f), new Color(0.90f, 0.22f, 0.27f, 0.02f), spriteMat);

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

        private static void CreateSeam(Transform panel, bool onRightEdge)
        {
            GameObject seam = new GameObject("BrassSeam");
            seam.transform.SetParent(panel, false);
            RectTransform rt = seam.AddComponent<RectTransform>();
            float edge = onRightEdge ? 1f : 0f;
            rt.anchorMin = new Vector2(edge, 0f);
            rt.anchorMax = new Vector2(edge, 1f);
            rt.pivot = new Vector2(edge, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(4f, 0f);
            seam.AddComponent<Image>().color = SteampunkArtGenerator.BrassGold;
        }

        private static GameObject CreateSubPanel(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = SteampunkArtGenerator.LoadSprite("UI_BrassPanel.png");
            img.type = Image.Type.Sliced;
            img.color = new Color(0.95f, 0.95f, 1f, 0.92f);
            return go;
        }

        private static CardView CreateIllustratedCardSlot(Transform parent, int slotIndex, Vector2 pos, Font font, CardData previewCard)
        {
            GameObject slotGo = new GameObject($"CardSlot_{slotIndex + 1}");
            slotGo.transform.SetParent(parent, false);
            RectTransform rt = slotGo.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(204f, 258f);

            Image frameImg = slotGo.AddComponent<Image>();
            frameImg.sprite = SteampunkArtGenerator.LoadSprite("UI_CardFrame.png");
            frameImg.type = Image.Type.Sliced;
            Button btn = slotGo.AddComponent<Button>();

            GameObject artGo = new GameObject("PortraitArt");
            artGo.transform.SetParent(slotGo.transform, false);
            RectTransform artRt = artGo.AddComponent<RectTransform>();
            artRt.anchorMin = Vector2.zero;
            artRt.anchorMax = Vector2.one;
            artRt.offsetMin = new Vector2(10f, 52f);
            artRt.offsetMax = new Vector2(-10f, -10f);
            Image artImg = artGo.AddComponent<Image>();
            artImg.sprite = previewCard != null ? previewCard.icon : null;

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
                font, 22, FontStyle.Bold, SteampunkArtGenerator.BrassHighlight, Vector2.zero, new Vector2(180f, 40f));

            GameObject badgeGo = new GameObject("CostBadge");
            badgeGo.transform.SetParent(slotGo.transform, false);
            RectTransform bRt = badgeGo.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 1f);
            bRt.anchorMax = new Vector2(0f, 1f);
            bRt.anchoredPosition = new Vector2(26f, -26f);
            bRt.sizeDelta = new Vector2(48f, 48f);
            badgeGo.AddComponent<Image>().sprite = SteampunkArtGenerator.LoadSprite("UI_CostBadge.png");

            Text costTxt = CreateText("CostText", badgeGo.transform,
                previewCard != null ? previewCard.energyCost.ToString() : "0",
                font, 26, FontStyle.Bold, Color.white, Vector2.zero, new Vector2(44f, 44f));

            GameObject hkGo = new GameObject("HotkeyBadge");
            hkGo.transform.SetParent(slotGo.transform, false);
            RectTransform hkRt = hkGo.AddComponent<RectTransform>();
            hkRt.anchorMin = new Vector2(1f, 1f);
            hkRt.anchorMax = new Vector2(1f, 1f);
            hkRt.anchoredPosition = new Vector2(-22f, -22f);
            hkRt.sizeDelta = new Vector2(32f, 32f);
            hkGo.AddComponent<Image>().color = new Color(0.06f, 0.07f, 0.13f, 0.85f);
            Text hkTxt = CreateText("HotkeyText", hkGo.transform, (slotIndex + 1).ToString(),
                font, 19, FontStyle.Bold, SteampunkArtGenerator.BrassGold, Vector2.zero, new Vector2(28f, 28f));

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

        private static void CreateMiniQueueCard(Transform parent, int idx, Vector2 pos, Font font, CardData qCard, out Image iconOut, out Text costOut)
        {
            GameObject go = new GameObject($"NextQueueCard_{idx + 1}");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(114f, 114f);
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
            bRt.sizeDelta = new Vector2(36f, 36f);
            badge.AddComponent<Image>().sprite = SteampunkArtGenerator.LoadSprite("UI_CostBadge.png");
            costOut = CreateText("CostNum", badge.transform, qCard != null ? qCard.energyCost.ToString() : "",
                font, 20, FontStyle.Bold, Color.white, Vector2.zero, new Vector2(30f, 30f));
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

            GameObject box = CreateSubPanel("ModalBox", overlay.transform, Vector2.zero, new Vector2(920f, 640f));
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

            GameObject modal = CreateSubPanel("ModalBox", overlay.transform, Vector2.zero, new Vector2(760f, 540f));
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
