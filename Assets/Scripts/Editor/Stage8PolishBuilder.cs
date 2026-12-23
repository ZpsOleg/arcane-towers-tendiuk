using System.IO;
using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Gameplay;
using ArcaneTowers.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// Stage 8 master polish pipeline:
    /// 1. Regenerates high-res SDF anti-aliased Steampunk 2D sprites (with Mipmaps/Trilinear).
    /// 2. Synthesizes Steampunk background music + 12 SFX WAV files.
    /// 3. Rebuilds all prefabs & scenes cleanly, adds animated rotating gears, drone rotors,
    ///    building damage cracks, ParticleSystem VFX prefabs, VFXManager, AudioManager, and Mute button.
    /// </summary>
    public static class Stage8PolishBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string BattleArenaScenePath = "Assets/Scenes/BattleArena.unity";
        private const string SpriteUnlitMaterialPath = "Assets/Art/Materials/SteampunkSpriteUnlit.mat";
        private const string ParticleMatPath = "Assets/Art/Materials/SteampunkParticleSpark.mat";
        private const string HealParticleMatPath = "Assets/Art/Materials/SteampunkParticleHeal.mat";

        [MenuItem("Arcane Towers/Build Stage 8 (Final Art, Animations, VFX, Audio)")]
        public static void BuildAll()
        {
            // 1. Generate high-res anti-aliased art & synthesized audio
            SteampunkArtGenerator.GenerateAllSprites();
            SteampunkAudioGenerator.GenerateAllAudio();

            // 2. Rebuild base stages cleanly with the upgraded sprites & 720x1280 portrait PlayerSettings
            Stage2And3Builder.BuildAll();
            Stage4And5Builder.BuildAll();
            Stage6And7Builder.BuildAll();

            Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteUnlitMaterialPath);
            Material sparkMat = CreateOrUpdateParticleMaterial(ParticleMatPath, "SoftSpark.png");
            Material healMat = CreateOrUpdateParticleMaterial(HealParticleMatPath, "HealCrossParticle.png");

            // 3. Upgrade building prefabs with rotating gear rings, pulsing cores & damage cracks
            UpgradeBuildingPrefab("Assets/Prefabs/Buildings/MainFortress.prefab", "FortressGearRing.png", 1.18f, 14f, spriteMat);
            UpgradeBuildingPrefab("Assets/Prefabs/Buildings/DefenseTower.prefab", "TowerGearRing.png", 0.95f, -22f, spriteMat);

            // 4. Upgrade Drone prefab with spinning copper rotors
            UpgradeDronePrefab("Assets/Prefabs/Units/Drone.prefab", spriteMat);

            // 5. Create BurstVFX prefabs with real Unity ParticleSystems
            CreateBurstVfxPrefab("Assets/Prefabs/VFX/SpawnVFX.prefab", "SpawnVFX",
                spriteMat, sparkMat, 0.55f, 0.25f, 1.35f, 14, 1.8f, 0.16f);
            CreateBurstVfxPrefab("Assets/Prefabs/VFX/HitVFX.prefab", "HitVFX",
                spriteMat, sparkMat, 0.30f, 0.15f, 0.65f, 10, 2.4f, 0.12f);
            CreateBurstVfxPrefab("Assets/Prefabs/VFX/DestroyVFX.prefab", "DestroyVFX",
                spriteMat, sparkMat, 0.72f, 0.45f, 2.2f, 28, 3.2f, 0.24f);
            CreateBurstVfxPrefab("Assets/Prefabs/VFX/HealBurstVFX.prefab", "HealBurstVFX",
                spriteMat, healMat, 0.85f, 0.45f, 1.8f, 18, 1.3f, 0.24f);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 6. Wire AudioManager into MainMenu & BattleArena, VFXManager + Mute button + UI polish into BattleArena
            WireVfxAndAudioOnly();
            Debug.Log("[ArcaneTowers] Stage 8 Visual, Animation, VFX, and Audio polish completed.");
        }

        public static void WireVfxAndAudioOnly()
        {
            PolishMainMenuScene();
            PolishBattleArenaScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static T LoadPrefabComponent<T>(string prefabPath) where T : Component
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            return go != null ? go.GetComponent<T>() : null;
        }

        public static void BuildAllAndCaptureScreenshots()
        {
            BuildAll();

            string screenshotDir = Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
                ".gemini", "antigravity", "brain", "7973ae6b-9d1a-4b96-a68c-4b7936c0a8f1");
            Directory.CreateDirectory(screenshotDir);

            CaptureMainMenuScreenshot(Path.Combine(screenshotDir, "stage8_main_menu.png"));
            CaptureBattleActionScreenshot(Path.Combine(screenshotDir, "stage8_battle_arena_action.png"));
        }

        private static Material CreateOrUpdateParticleMaterial(string matPath, string spriteFile)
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

            // Enable transparent surface for URP Particles/Unlit
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            mat.renderQueue = 3000;
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void UpgradeBuildingPrefab(string prefabPath, string gearSprite, float scale, float gearSpeed, Material spriteMat)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Transform intact = root.transform.Find("IntactVisuals");
            if (intact != null)
            {
                // Add rotating outer gear ring behind body
                Transform oldGear = intact.Find("GearRing");
                if (oldGear != null) Object.DestroyImmediate(oldGear.gameObject);

                GameObject gearGo = new GameObject("GearRing");
                gearGo.transform.SetParent(intact, false);
                gearGo.transform.localScale = Vector3.one * scale;
                SpriteRenderer gearSr = gearGo.AddComponent<SpriteRenderer>();
                gearSr.sprite = SteampunkArtGenerator.LoadSprite(gearSprite);
                gearSr.sharedMaterial = spriteMat;
                gearSr.sortingOrder = 9;
                AmbientVisualAnimator gearAnim = gearGo.AddComponent<AmbientVisualAnimator>();
                SetSerializedField(gearAnim, "rotationDegreesPerSecond", gearSpeed);

                // Add smooth pulsing glow to ReactorCore
                Transform core = intact.Find("ReactorCore");
                if (core != null)
                {
                    AmbientVisualAnimator coreAnim = core.GetComponent<AmbientVisualAnimator>();
                    if (coreAnim == null) coreAnim = core.gameObject.AddComponent<AmbientVisualAnimator>();
                    SetSerializedField(coreAnim, "enablePulse", true);
                    SetSerializedField(coreAnim, "pulseSpeed", 3.2f);
                    SetSerializedField(coreAnim, "pulseAmplitude", 0.12f);
                }
            }

            // Add DamagedVisuals crack overlay
            Transform oldDamaged = root.transform.Find("DamagedVisuals");
            if (oldDamaged != null) Object.DestroyImmediate(oldDamaged.gameObject);

            GameObject damagedGo = new GameObject("DamagedVisuals");
            damagedGo.transform.SetParent(root.transform, false);
            damagedGo.transform.localScale = Vector3.one * (scale * 0.95f);
            SpriteRenderer dmgSr = damagedGo.AddComponent<SpriteRenderer>();
            dmgSr.sprite = SteampunkArtGenerator.LoadSprite("DamageCracks.png");
            dmgSr.sharedMaterial = spriteMat;
            dmgSr.sortingOrder = 15;
            damagedGo.SetActive(false);

            Building building = root.GetComponent<Building>();
            if (building != null)
            {
                SetSerializedField(building, "damagedVisuals", damagedGo);
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void UpgradeDronePrefab(string prefabPath, Material spriteMat)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Transform body = root.transform.Find("VisualRoot/Body");
            if (body != null)
            {
                AddRotor(body, "LeftRotor", new Vector3(-0.28f, 0f, 0f), 960f, spriteMat);
                AddRotor(body, "RightRotor", new Vector3(0.28f, 0f, 0f), -960f, spriteMat);
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void AddRotor(Transform parent, string name, Vector3 localPos, float speed, Material spriteMat)
        {
            Transform old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * 0.56f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SteampunkArtGenerator.LoadSprite("DroneRotor.png");
            sr.sharedMaterial = spriteMat;
            sr.sortingOrder = 23;

            AmbientVisualAnimator anim = go.AddComponent<AmbientVisualAnimator>();
            SetSerializedField(anim, "rotationDegreesPerSecond", speed);
        }

        private static BurstVFX CreateBurstVfxPrefab(
            string path, string name, Material spriteMat, Material particleMat,
            float duration, float startScale, float endScale,
            int particleCount, float particleSpeed, float particleSize)
        {
            GameObject root = new GameObject(name);

            GameObject ringGo = new GameObject("Ring");
            ringGo.transform.SetParent(root.transform, false);
            SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = SteampunkArtGenerator.LoadSprite("SpellAreaRing.png");
            ringSr.sharedMaterial = spriteMat;
            ringSr.sortingOrder = 28;

            GameObject psGo = new GameObject("Particles");
            psGo.transform.SetParent(root.transform, false);
            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.duration = duration;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(duration * 0.6f, duration * 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(particleSpeed * 0.4f, particleSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(particleSize * 0.65f, particleSize * 1.2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)particleCount) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = startScale * 0.45f;

            ParticleSystem.ColorOverLifetimeModule colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = grad;

            ParticleSystemRenderer psr = psGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = particleMat;
            psr.sortingOrder = 29;

            BurstVFX vfx = root.AddComponent<BurstVFX>();
            SetSerializedField(vfx, "ringRenderer", ringSr);
            SetSerializedField(vfx, "particles", ps);
            SetSerializedField(vfx, "duration", duration);
            SetSerializedField(vfx, "startScale", startScale);
            SetSerializedField(vfx, "endScale", endScale);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved.GetComponent<BurstVFX>();
        }

        private static void PolishMainMenuScene()
        {
            Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            CreateOrUpdateAudioManager();

            // Add subtle crisp Outline to TitleText & buttons for visual polish
            AddTextOutlines(GameObject.Find("MainMenuCanvas"));
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static void PolishBattleArenaScene()
        {
            Scene scene = EditorSceneManager.OpenScene(BattleArenaScenePath, OpenSceneMode.Single);

            BurstVFX spawnVfx = LoadPrefabComponent<BurstVFX>("Assets/Prefabs/VFX/SpawnVFX.prefab");
            BurstVFX hitVfx = LoadPrefabComponent<BurstVFX>("Assets/Prefabs/VFX/HitVFX.prefab");
            BurstVFX destroyVfx = LoadPrefabComponent<BurstVFX>("Assets/Prefabs/VFX/DestroyVFX.prefab");
            BurstVFX healVfx = LoadPrefabComponent<BurstVFX>("Assets/Prefabs/VFX/HealBurstVFX.prefab");
            Debug.Log($"[ArcaneTowers] Loaded VFX prefabs inside BattleArena (spawn={spawnVfx != null}, hit={hitVfx != null}, destroy={destroyVfx != null}, heal={healVfx != null})");

            CreateOrUpdateAudioManager();

            // VFXManager under Systems
            GameObject systemsRoot = GameObject.Find("Systems");
            Transform oldVfxMgr = systemsRoot.transform.Find("VFXManager");
            if (oldVfxMgr != null) Object.DestroyImmediate(oldVfxMgr.gameObject);

            GameObject vfxGo = new GameObject("VFXManager");
            vfxGo.transform.SetParent(systemsRoot.transform, false);
            VFXManager vfxMgr = vfxGo.AddComponent<VFXManager>();
            SetSerializedField(vfxMgr, "spawnVfxPrefab", spawnVfx);
            SetSerializedField(vfxMgr, "hitVfxPrefab", hitVfx);
            SetSerializedField(vfxMgr, "destroyVfxPrefab", destroyVfx);
            SetSerializedField(vfxMgr, "healBurstVfxPrefab", healVfx);
            SetSerializedField(vfxMgr, "cameraTransform", Camera.main.transform);

            // Add Mute button in TopBar next to MENU button
            GameObject canvasGo = GameObject.Find("BattleHUDCanvas");
            BattleHUDController hud = canvasGo.GetComponent<BattleHUDController>();
            Transform topBar = canvasGo.transform.Find("TopBar");
            Transform oldMute = topBar.Find("MuteButton");
            if (oldMute != null) Object.DestroyImmediate(oldMute.gameObject);

            // Shift timer slightly left to make clean room for Mute + Menu buttons
            Transform timerTf = topBar.Find("MatchTimerText");
            if (timerTf != null) timerTf.GetComponent<RectTransform>().anchoredPosition = new Vector2(-10f, 0f);

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            GameObject muteGo = new GameObject("MuteButton");
            muteGo.transform.SetParent(topBar, false);
            RectTransform mRt = muteGo.AddComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.5f, 0.5f);
            mRt.anchorMax = new Vector2(0.5f, 0.5f);
            mRt.anchoredPosition = new Vector2(248f, 0f);
            mRt.sizeDelta = new Vector2(138f, 74f);
            Image mImg = muteGo.AddComponent<Image>();
            mImg.sprite = SteampunkArtGenerator.LoadSprite("UI_BrassButton.png");
            mImg.type = Image.Type.Sliced;
            Button muteBtn = muteGo.AddComponent<Button>();

            GameObject lblGo = new GameObject("Label");
            lblGo.transform.SetParent(muteGo.transform, false);
            RectTransform lblRt = lblGo.AddComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;
            Text muteTxt = lblGo.AddComponent<Text>();
            muteTxt.text = "ЗВУК";
            muteTxt.font = uiFont;
            muteTxt.fontSize = 26;
            muteTxt.fontStyle = FontStyle.Bold;
            muteTxt.color = SteampunkArtGenerator.BrassHighlight;
            muteTxt.alignment = TextAnchor.MiddleCenter;

            SetSerializedField(hud, "muteButton", muteBtn);
            SetSerializedField(hud, "muteButtonText", muteTxt);

            AddTextOutlines(canvasGo);
            EditorSceneManager.SaveScene(scene, BattleArenaScenePath);
        }

        private static AudioManager CreateOrUpdateAudioManager()
        {
            GameObject existing = GameObject.Find("AudioManager");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject go = new GameObject("AudioManager");
            AudioSource musicSource = go.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;

            AudioSource sfxSource = go.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;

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
            return am;
        }

        private static void AddTextOutlines(GameObject root)
        {
            if (root == null) return;
            foreach (Text t in root.GetComponentsInChildren<Text>(true))
            {
                if (t.GetComponent<Outline>() == null)
                {
                    Outline o = t.gameObject.AddComponent<Outline>();
                    o.effectColor = new Color(0.04f, 0.05f, 0.09f, 0.85f);
                    o.effectDistance = new Vector2(1.5f, -1.5f);
                }
            }
        }

        private static void CaptureMainMenuScreenshot(string outputPath)
        {
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            RenderSceneToPng(outputPath);
        }

        private static void CaptureBattleActionScreenshot(string outputPath)
        {
            EditorSceneManager.OpenScene(BattleArenaScenePath, OpenSceneMode.Single);

            // Temporary showcase of upgraded high-res units, rotors, damage cracks & spell rings (NOT saved!)
            GameObject showcase = new GameObject("_TempStage8Showcase");
            SpawnPreview("Assets/Prefabs/Units/Warrior.prefab", showcase.transform, new Vector3(-3.1f, -1.4f, 0f), SteampunkArtGenerator.PlayerAether);
            SpawnPreview("Assets/Prefabs/Units/Archer.prefab", showcase.transform, new Vector3(-2.1f, -2.0f, 0f), SteampunkArtGenerator.PlayerAether);
            SpawnPreview("Assets/Prefabs/Units/Golem.prefab", showcase.transform, new Vector3(3.1f, -1.3f, 0f), SteampunkArtGenerator.PlayerAether);
            SpawnPreview("Assets/Prefabs/Units/Drone.prefab", showcase.transform, new Vector3(2.2f, 0.2f, 0f), SteampunkArtGenerator.PlayerAether);

            SpawnPreview("Assets/Prefabs/Units/Warrior.prefab", showcase.transform, new Vector3(-3.1f, 1.3f, 0f), SteampunkArtGenerator.AiCrimson);
            SpawnPreview("Assets/Prefabs/Units/Golem.prefab", showcase.transform, new Vector3(3.1f, 1.5f, 0f), SteampunkArtGenerator.AiCrimson);

            // Preview active Fireball & Heal area effects
            GameObject spellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/SpellAreaVFX.prefab");
            if (spellPrefab != null)
            {
                GameObject fb = (GameObject)PrefabUtility.InstantiatePrefab(spellPrefab, showcase.transform);
                fb.transform.position = new Vector3(-3.1f, 1.3f, 0f);
                fb.GetComponent<SpellEffectVisual>().Initialize(2.1f, new Color(1f, 0.45f, 0.15f, 1f));

                GameObject hl = (GameObject)PrefabUtility.InstantiatePrefab(spellPrefab, showcase.transform);
                hl.transform.position = new Vector3(3.1f, -1.3f, 0f);
                hl.GetComponent<SpellEffectVisual>().Initialize(2.3f, new Color(0.35f, 0.95f, 0.72f, 1f));
            }

            // Show cracks preview on AI_LeftTower
            GameObject aiLeftTower = GameObject.Find("AI_LeftTower");
            Transform dmgVis = aiLeftTower != null ? aiLeftTower.transform.Find("DamagedVisuals") : null;
            if (dmgVis != null) dmgVis.gameObject.SetActive(true);

            RenderSceneToPng(outputPath);

            if (dmgVis != null) dmgVis.gameObject.SetActive(false);
            Object.DestroyImmediate(showcase);
        }

        private static void SpawnPreview(string prefabPath, Transform parent, Vector3 pos, Color teamColor)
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

        private static void RenderSceneToPng(string outputPath)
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

            RenderTexture rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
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

            File.WriteAllBytes(outputPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            for (int i = 0; i < canvases.Length; i++)
            {
                canvases[i].renderMode = prevModes[i];
            }

            Debug.Log($"[ArcaneTowers] Captured Stage 8 screenshot: {outputPath}");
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
