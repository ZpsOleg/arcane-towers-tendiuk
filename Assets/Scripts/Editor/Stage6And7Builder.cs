using System.IO;
using System.Linq;
using ArcaneTowers.Core;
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
    /// Wires Stage 6 (SpellAreaVFX prefab, SpellCaster, UnitSpawner, PlayerInputController, PlacementPreview, FeedbackText)
    /// and Stage 7 (AIController, MatchManager, ResultPanel UI) into BattleArena.unity.
    /// </summary>
    public static class Stage6And7Builder
    {
        private const string BattleArenaScenePath = "Assets/Scenes/BattleArena.unity";
        private const string SpriteUnlitMaterialPath = "Assets/Art/Materials/SteampunkSpriteUnlit.mat";
        private const string SpellVfxPrefabPath = "Assets/Prefabs/VFX/SpellAreaVFX.prefab";

        [MenuItem("Arcane Towers/Build Stage 6 & 7 (Spells, Input, AI, Match Flow)")]
        public static void BuildAll()
        {
            SteampunkArtGenerator.GenerateUnitAndSpellSprites();
            Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteUnlitMaterialPath);

            SpellEffectVisual spellVfxPrefab = CreateSpellVfxPrefab(spriteMat);
            WireBattleArena(spellVfxPrefab, spriteMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArcaneTowers] Stage 6 & 7 build completed successfully.");
        }

        public static void BuildAllAndCaptureScreenshot()
        {
            BuildAll();

            string screenshotDir = Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
                ".gemini", "antigravity", "brain", "7973ae6b-9d1a-4b96-a68c-4b7936c0a8f1");
            Directory.CreateDirectory(screenshotDir);

            CaptureResultPanelPreview(Path.Combine(screenshotDir, "stage6_7_result_panel.png"));
        }

        private static SpellEffectVisual CreateSpellVfxPrefab(Material spriteMat)
        {
            if (!Directory.Exists("Assets/Prefabs/VFX"))
            {
                Directory.CreateDirectory("Assets/Prefabs/VFX");
            }

            GameObject root = new GameObject("SpellAreaVFX");

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(root.transform, false);
            SpriteRenderer fillSr = fillGo.AddComponent<SpriteRenderer>();
            fillSr.sprite = SteampunkArtGenerator.LoadSprite("SpellAreaFill.png");
            fillSr.sharedMaterial = spriteMat;
            fillSr.sortingOrder = 26;

            GameObject ringGo = new GameObject("Ring");
            ringGo.transform.SetParent(root.transform, false);
            SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = SteampunkArtGenerator.LoadSprite("SpellAreaRing.png");
            ringSr.sharedMaterial = spriteMat;
            ringSr.sortingOrder = 27;

            SpellEffectVisual vfx = root.AddComponent<SpellEffectVisual>();
            SetSerializedField(vfx, "ringRenderer", ringSr);
            SetSerializedField(vfx, "fillRenderer", fillSr);
            SetSerializedField(vfx, "duration", 0.65f);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, SpellVfxPrefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<SpellEffectVisual>();
        }

        private static void WireBattleArena(SpellEffectVisual spellVfxPrefab, Material spriteMat)
        {
            Scene scene = EditorSceneManager.OpenScene(BattleArenaScenePath, OpenSceneMode.Single);

            GameObject systemsRoot = GameObject.Find("Systems");
            if (systemsRoot == null) systemsRoot = new GameObject("Systems");

            // Units container
            GameObject unitsRoot = GameObject.Find("Units");
            if (unitsRoot == null) unitsRoot = new GameObject("Units");

            // Find existing scene objects
            LaneWaypoints[] lanes = Object.FindObjectsByType<LaneWaypoints>();
            LaneWaypoints leftLane = lanes.Single(l => l.LaneId == LaneId.Left);
            LaneWaypoints rightLane = lanes.Single(l => l.LaneId == LaneId.Right);

            Building playerFortress = GameObject.Find("Player_MainFortress").GetComponent<Building>();
            Building playerLeftTower = GameObject.Find("Player_LeftTower").GetComponent<Building>();
            Building playerRightTower = GameObject.Find("Player_RightTower").GetComponent<Building>();
            Building aiFortress = GameObject.Find("AI_MainFortress").GetComponent<Building>();
            Building aiLeftTower = GameObject.Find("AI_LeftTower").GetComponent<Building>();
            Building aiRightTower = GameObject.Find("AI_RightTower").GetComponent<Building>();

            EnergySystem playerEnergy = GameObject.Find("PlayerEnergy").GetComponent<EnergySystem>();
            EnergySystem aiEnergy = GameObject.Find("AIEnergy").GetComponent<EnergySystem>();
            CardDeck playerDeck = GameObject.Find("PlayerDeck").GetComponent<CardDeck>();
            CardDeck aiDeck = GameObject.Find("AIDeck").GetComponent<CardDeck>();

            GameObject canvasGo = GameObject.Find("BattleHUDCanvas");
            BattleHUDController hud = canvasGo.GetComponent<BattleHUDController>();
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 1. UnitSpawner
            UnitSpawner spawner = GetOrCreateChildComponent<UnitSpawner>(systemsRoot.transform, "UnitSpawner");
            SetSerializedField(spawner, "leftLane", leftLane);
            SetSerializedField(spawner, "rightLane", rightLane);
            SetSerializedField(spawner, "unitsContainer", unitsRoot.transform);

            // 2. SpellCaster
            SpellCaster spellCaster = GetOrCreateChildComponent<SpellCaster>(systemsRoot.transform, "SpellCaster");
            SetSerializedField(spellCaster, "spellVisualPrefab", spellVfxPrefab);

            // 3. MatchManager
            MatchManager matchManager = GetOrCreateChildComponent<MatchManager>(systemsRoot.transform, "MatchManager");

            // 4. AIController
            AIController aiController = GetOrCreateChildComponent<AIController>(systemsRoot.transform, "AIController");
            SetSerializedField(aiController, "matchManager", matchManager);
            SetSerializedField(aiController, "aiEnergy", aiEnergy);
            SetSerializedField(aiController, "aiDeck", aiDeck);
            SetSerializedField(aiController, "unitSpawner", spawner);
            SetSerializedField(aiController, "spellCaster", spellCaster);

            // 5. PlacementPreview world object
            Transform oldPreview = GameObject.Find("PlacementPreview")?.transform;
            if (oldPreview != null) Object.DestroyImmediate(oldPreview.gameObject);

            GameObject previewGo = new GameObject("PlacementPreview");
            SpriteRenderer previewSr = previewGo.AddComponent<SpriteRenderer>();
            previewSr.sprite = SteampunkArtGenerator.LoadSprite("SpellAreaRing.png");
            previewSr.sharedMaterial = spriteMat;
            previewSr.sortingOrder = 24;
            previewGo.SetActive(false);

            // 6. FeedbackText on HUD
            Transform oldFeedback = canvasGo.transform.Find("FeedbackText");
            if (oldFeedback != null) Object.DestroyImmediate(oldFeedback.gameObject);
            Text feedbackText = CreateHUDText("FeedbackText", canvasGo.transform, "", uiFont, 30,
                new Color(1f, 0.84f, 0.45f, 1f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 354f), new Vector2(880f, 52f));

            // 7. PlayerInputController
            PlayerInputController inputCtrl = GetOrCreateChildComponent<PlayerInputController>(systemsRoot.transform, "PlayerInputController");
            SetSerializedField(inputCtrl, "mainCamera", Camera.main);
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

            // 8. ResultPanel UI (hidden by default)
            Transform oldResult = canvasGo.transform.Find("ResultPanel");
            if (oldResult != null) Object.DestroyImmediate(oldResult.gameObject);
            ResultPanel resultPanel = BuildResultPanelUI(canvasGo.transform, matchManager, uiFont);

            // Wire MatchManager references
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

        private static ResultPanel BuildResultPanelUI(Transform canvasTransform, MatchManager matchManager, Font font)
        {
            GameObject overlay = new GameObject("ResultPanel");
            overlay.transform.SetParent(canvasTransform, false);
            RectTransform ovRt = overlay.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;

            Image dimBg = overlay.AddComponent<Image>();
            dimBg.color = new Color(0.05f, 0.06f, 0.10f, 0.78f);

            // Center Steampunk Brass Modal Box
            GameObject modal = new GameObject("ModalBox");
            modal.transform.SetParent(overlay.transform, false);
            RectTransform mRt = modal.AddComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.5f, 0.5f);
            mRt.anchorMax = new Vector2(0.5f, 0.5f);
            mRt.anchoredPosition = Vector2.zero;
            mRt.sizeDelta = new Vector2(820f, 660f);

            Image mImg = modal.AddComponent<Image>();
            mImg.sprite = SteampunkArtGenerator.LoadSprite("UI_BrassPanel.png");
            mImg.type = Image.Type.Sliced;

            Text titleText = CreateHUDText("ResultTitleText", modal.transform, "VICTORY", font, 84,
                SteampunkArtGenerator.PlayerAetherGlow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 185f), new Vector2(740f, 110f));

            Text reasonText = CreateHUDText("ResultReasonText", modal.transform, "Ворожу Реакторну Фортецю знищено!",
                font, 30, new Color(0.90f, 0.92f, 0.96f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 55f), new Vector2(720f, 110f));

            Button restartBtn = CreateModalButton("RestartButton", modal.transform, "RESTART", font, 38,
                new Vector2(0f, -95f), new Vector2(460f, 96f), "UI_BrassButton_Primary.png");

            Button menuBtn = CreateModalButton("MainMenuButton", modal.transform, "MAIN MENU", font, 32,
                new Vector2(0f, -215f), new Vector2(360f, 80f), "UI_BrassButton.png");

            ResultPanel rp = overlay.AddComponent<ResultPanel>();
            SetSerializedField(rp, "matchManager", matchManager);
            SetSerializedField(rp, "panelRoot", overlay);
            SetSerializedField(rp, "titleText", titleText);
            SetSerializedField(rp, "reasonText", reasonText);
            SetSerializedField(rp, "restartButton", restartBtn);
            SetSerializedField(rp, "mainMenuButton", menuBtn);

            overlay.SetActive(false);
            return rp;
        }

        private static void CaptureResultPanelPreview(string outputPngPath)
        {
            EditorSceneManager.OpenScene(BattleArenaScenePath, OpenSceneMode.Single);
            Camera cam = Camera.main;

            // Temporarily show ResultPanel in Edit Mode for screenshot (not saved!)
            GameObject canvasGo = GameObject.Find("BattleHUDCanvas");
            GameObject resultOverlay = canvasGo.transform.Find("ResultPanel").gameObject;
            resultOverlay.SetActive(true);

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

            resultOverlay.SetActive(false);
            for (int i = 0; i < canvases.Length; i++)
            {
                canvases[i].renderMode = prevModes[i];
            }

            Debug.Log($"[ArcaneTowers] Captured ResultPanel screenshot: {outputPngPath}");
        }

        private static T GetOrCreateChildComponent<T>(Transform parent, string name) where T : Component
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null) go.transform.SetParent(parent, false);
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }

        private static Text CreateHUDText(
            string name, Transform parent, string text, Font font, int size, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            Text t = go.AddComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static Button CreateModalButton(
            string name, Transform parent, string label, Font font, int fontSize,
            Vector2 pos, Vector2 sizeDelta, string spriteFile)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            Image img = go.AddComponent<Image>();
            img.sprite = SteampunkArtGenerator.LoadSprite(spriteFile);
            img.type = Image.Type.Sliced;

            Button btn = go.AddComponent<Button>();
            CreateHUDText("Label", go.transform, label, font, fontSize, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, sizeDelta);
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
