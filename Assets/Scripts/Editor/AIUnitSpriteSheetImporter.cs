using System.IO;
using ArcaneTowers.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// Slices AI-generated 2x2 character animation sprite sheets (Top-Left/Top-Right = Walk 0/1,
    /// Bottom-Left/Bottom-Right = Attack 0/1) on #00FF00 chroma-key green into clean,
    /// baseline-aligned transparent 256x256 PNG frames and wires them onto all 4 Unit Prefabs
    /// with sleek dark-centered glowing tactical oval bases.
    /// </summary>
    public static class AIUnitSpriteSheetImporter
    {
        public const string UnitsAnimDir = "Assets/Art/AnimatedUnits";
        private const string BattleArenaScenePath = "Assets/Scenes/BattleArena.unity";
        private const string SpriteUnlitMaterialPath = "Assets/Art/Materials/SteampunkSpriteUnlit.mat";

        private static string ArtifactDir => Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
            ".gemini", "antigravity", "brain", "7973ae6b-9d1a-4b96-a68c-4b7936c0a8f1");

        // Filenames populated after image generation completes
        public static string WarriorSheetFile = "clockwork_knight_spritesheet_v3_1797789916686.jpg";
        public static string ArcherSheetFile = "aether_crossbowman_spritesheet_1797789869805.jpg";
        public static string GolemSheetFile = "steam_boiler_golem_spritesheet_v3_1797789941979.jpg";
        public static string DroneSheetFile = "aether_clockwork_drone_sheet_1797789872625.jpg";

        [MenuItem("Arcane Towers/Import AI Unit 2x2 Sprite Sheets")]
        public static void ImportAllSheetsAndCapture()
        {
            Directory.CreateDirectory(UnitsAnimDir);
            Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteUnlitMaterialPath);

            // 1. Create sleek dark-centered glowing oval tactical base (matching reference style!)
            Sprite ovalBase = CreateDarkOvalBaseSprite();

            // 2. Slice & chroma-key each 2x2 sheet (2 Walk + 2 Attack frames)
            Slice2x2Sheet(WarriorSheetFile, "Warrior");
            Slice2x2Sheet(ArcherSheetFile, "Archer");
            Slice2x2Sheet(GolemSheetFile, "Golem");
            Slice2x2Sheet(DroneSheetFile, "Drone");

            AssetDatabase.Refresh();

            // 3. Wire 2-walk / 2-attack frames + dark glowing oval bases onto all 4 Unit Prefabs
            WireUnitPrefab("Assets/Prefabs/Units/Warrior.prefab", "Warrior", 1.22f, false, 5.5f, 6.5f, spriteMat, ovalBase);
            WireUnitPrefab("Assets/Prefabs/Units/Archer.prefab", "Archer", 1.15f, false, 5.5f, 6.5f, spriteMat, ovalBase);
            WireUnitPrefab("Assets/Prefabs/Units/Golem.prefab", "Golem", 1.52f, false, 4.2f, 5.2f, spriteMat, ovalBase);
            WireUnitPrefab("Assets/Prefabs/Units/Drone.prefab", "Drone", 1.18f, true, 7.5f, 7.0f, spriteMat, ovalBase);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 4. Capture crisp 1920x1080 showcase screenshot
            CaptureShowcaseScreenshot(Path.Combine(ArtifactDir, "v3_ai_units_battle_arena.png"));
            Debug.Log("[ArcaneTowers] AI 2x2 Unit Sprite Sheets imported, wired, and screenshotted.");
        }

        private static Sprite CreateDarkOvalBaseSprite()
        {
            int w = 256;
            int h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            float rx = w * 0.46f;
            float ry = h * 0.42f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - c.x) / rx;
                    float dy = (y - c.y) / ry;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 1.06f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    if (d <= 0.84f)
                    {
                        // Dark moody interior shadow disc (tinted subtly by team color at edges)
                        float edge = Mathf.Clamp01((d - 0.55f) / 0.29f);
                        float darkVal = Mathf.Lerp(0.08f, 0.22f, edge);
                        tex.SetPixel(x, y, new Color(darkVal, darkVal, darkVal, Mathf.Lerp(0.76f, 0.86f, edge)));
                    }
                    else
                    {
                        // Bright crisp white outer tactical ring (takes full Cobalt / Crimson team color!)
                        float outerFade = Mathf.Clamp01((1.03f - d) / 0.08f);
                        float innerFade = Mathf.Clamp01((d - 0.82f) / 0.06f);
                        float a = outerFade * innerFade;
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a * 1.15f)));
                    }
                }
            }

            tex.Apply();
            string path = $"{SteampunkArtGenerator.OutputDir}/UnitBaseOval.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            ConfigureSpriteImporter(path, 256f, true);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void Slice2x2Sheet(string sheetFileName, string unitPrefix)
        {
            if (string.IsNullOrEmpty(sheetFileName))
            {
                Debug.LogWarning($"[ArcaneTowers] No sheet file specified for {unitPrefix}, skipping.");
                return;
            }

            string srcPath = Path.Combine(ArtifactDir, sheetFileName);
            if (!File.Exists(srcPath))
            {
                Debug.LogError($"[ArcaneTowers] Missing AI unit sheet: {srcPath}");
                return;
            }

            // Clean up old extra frames if they existed from procedural V2 (2 walk + 2 attack only!)
            DeleteAssetIfExists($"{UnitsAnimDir}/{unitPrefix}_Walk_2.png");
            DeleteAssetIfExists($"{UnitsAnimDir}/{unitPrefix}_Walk_3.png");
            DeleteAssetIfExists($"{UnitsAnimDir}/{unitPrefix}_Attack_2.png");

            byte[] bytes = File.ReadAllBytes(srcPath);
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(bytes);

            int halfW = src.width / 2;
            int halfH = src.height / 2;

            // Unity Texture2D Y=0 is bottom!
            // Top-Left = Walk_0, Top-Right = Walk_1, Bottom-Left = Attack_0, Bottom-Right = Attack_1
            (int ox, int oy, string outName)[] cells =
            {
                (0, halfH, $"{unitPrefix}_Walk_0.png"),
                (halfW, halfH, $"{unitPrefix}_Walk_1.png"),
                (0, 0, $"{unitPrefix}_Attack_0.png"),
                (halfW, 0, $"{unitPrefix}_Attack_1.png")
            };

            // Pass 1: Chroma-key all 4 cells and find max character size for uniform scaling across frames
            Texture2D[] keyedCells = new Texture2D[4];
            RectInt[] bounds = new RectInt[4];
            int maxDim = 64;

            for (int i = 0; i < 4; i++)
            {
                Texture2D cell = ExtractAndChromaKeyCell(src, cells[i].ox, cells[i].oy, halfW, halfH, out RectInt b);
                keyedCells[i] = cell;
                bounds[i] = b;
                maxDim = Mathf.Max(maxDim, Mathf.Max(b.width, b.height));
            }

            Object.DestroyImmediate(src);

            // Pass 2: Place each frame bottom-aligned into a uniform square canvas (with small margin) and save at 256x256!
            int paddedSide = maxDim + 24;
            for (int i = 0; i < 4; i++)
            {
                Texture2D aligned = new Texture2D(paddedSide, paddedSide, TextureFormat.RGBA32, false);
                aligned.SetPixels(new Color[paddedSide * paddedSide]);

                RectInt b = bounds[i];
                int dstX = (paddedSide - b.width) / 2;
                int dstY = 12; // Consistent feet baseline at bottom!

                for (int y = 0; y < b.height; y++)
                {
                    for (int x = 0; x < b.width; x++)
                    {
                        aligned.SetPixel(dstX + x, dstY + y, keyedCells[i].GetPixel(b.x + x, b.y + y));
                    }
                }
                aligned.Apply();

                Texture2D final256 = ResizeBilinear(aligned, 256, 256);
                Object.DestroyImmediate(aligned);
                Object.DestroyImmediate(keyedCells[i]);

                string dstAssetPath = $"{UnitsAnimDir}/{cells[i].outName}";
                File.WriteAllBytes(dstAssetPath, final256.EncodeToPNG());
                Object.DestroyImmediate(final256);

                ConfigureSpriteImporter(dstAssetPath, 220f, true);
            }
        }

        private static Texture2D ExtractAndChromaKeyCell(Texture2D src, int ox, int oy, int w, int h, out RectInt tightBounds)
        {
            Texture2D cell = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = src.GetPixels(ox, oy, w, h);

            int minX = w, maxX = 0, minY = h, maxY = 0;
            // Trim 4px outer seam of each quadrant to ignore any faint border line
            int borderSkip = 4;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    if (x < borderSkip || x >= w - borderSkip || y < borderSkip || y >= h - borderSkip)
                    {
                        pixels[idx] = Color.clear;
                        continue;
                    }

                    Color c = pixels[idx];
                    float maxRB = Mathf.Max(c.r, c.b);
                    float greenExcess = c.g - maxRB;

                    float alpha;
                    if (greenExcess > 0.22f && c.g > 0.32f)
                    {
                        alpha = 0f;
                    }
                    else if (greenExcess > 0.05f && c.g > 0.22f)
                    {
                        alpha = 1f - Mathf.Clamp01((greenExcess - 0.05f) / 0.17f);
                        c.g = Mathf.Min(c.g, maxRB + 0.02f);
                    }
                    else
                    {
                        alpha = 1f;
                        if (greenExcess > 0.015f)
                        {
                            c.g = Mathf.Lerp(c.g, maxRB, 0.55f);
                        }
                    }

                    c.a = alpha;
                    pixels[idx] = c;

                    if (alpha > 0.25f)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            cell.SetPixels(pixels);
            cell.Apply();

            if (maxX <= minX || maxY <= minY)
            {
                tightBounds = new RectInt(0, 0, w, h);
            }
            else
            {
                tightBounds = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
            }

            return cell;
        }

        private static void WireUnitPrefab(
            string prefabPath, string prefix, float scale, bool isAir, float walkFps, float attackFps,
            Material spriteMat, Sprite ovalBaseSprite)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);

            Sprite[] walkFrames =
            {
                AssetDatabase.LoadAssetAtPath<Sprite>($"{UnitsAnimDir}/{prefix}_Walk_0.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>($"{UnitsAnimDir}/{prefix}_Walk_1.png")
            };
            Sprite[] attackFrames =
            {
                AssetDatabase.LoadAssetAtPath<Sprite>($"{UnitsAnimDir}/{prefix}_Attack_0.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>($"{UnitsAnimDir}/{prefix}_Attack_1.png")
            };

            // Dark-centered glowing cobalt/crimson oval base directly under the feet (matching reference photo!)
            Transform accentTf = root.transform.Find("VisualRoot/TeamAccent");
            if (accentTf != null && ovalBaseSprite != null)
            {
                accentTf.localPosition = new Vector3(0f, isAir ? -0.46f : -0.36f, 0f);
                accentTf.localScale = new Vector3(scale * 0.92f, scale * 0.88f, 1f);
                SpriteRenderer accentSr = accentTf.GetComponent<SpriteRenderer>();
                accentSr.sprite = ovalBaseSprite;
                accentSr.sharedMaterial = spriteMat;
                accentSr.sortingOrder = isAir ? 18 : 14;
            }

            Transform shadowTf = root.transform.Find("Shadow");
            if (shadowTf != null)
            {
                shadowTf.gameObject.SetActive(isAir); // Ground units use the dark oval tactical base cleanly!
            }

            Transform bodyTf = root.transform.Find("VisualRoot/Body");
            SpriteRenderer bodySr = null;
            if (bodyTf != null)
            {
                bodyTf.localScale = Vector3.one * scale;
                bodyTf.localPosition = new Vector3(0f, isAir ? 0.14f : 0.06f, 0f);
                bodySr = bodyTf.GetComponent<SpriteRenderer>();
                bodySr.sprite = walkFrames[0];
                bodySr.sharedMaterial = spriteMat;
                bodySr.color = Color.white;
                bodySr.sortingOrder = isAir ? 22 : 16;
            }

            UnitSpriteAnimator anim = root.GetComponent<UnitSpriteAnimator>();
            if (anim == null) anim = root.AddComponent<UnitSpriteAnimator>();

            SerializedObject animSo = new SerializedObject(anim);
            animSo.FindProperty("targetRenderer").objectReferenceValue = bodySr;
            SetSpriteArray(animSo, "walkFrames", walkFrames);
            SetSpriteArray(animSo, "attackFrames", attackFrames);
            animSo.FindProperty("walkFps").floatValue = walkFps;
            animSo.FindProperty("attackFps").floatValue = attackFps;
            animSo.ApplyModifiedPropertiesWithoutUndo();

            Transform hpBar = root.transform.Find("HealthBar");
            if (hpBar != null)
            {
                hpBar.localPosition = new Vector3(0f, scale * 0.64f + (isAir ? 0.20f : 0.10f), 0f);
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void CaptureShowcaseScreenshot(string outputPath)
        {
            EditorSceneManager.OpenScene(BattleArenaScenePath, OpenSceneMode.Single);
            GameObject showcase = new GameObject("_TempAIUnitsShowcase");

            SpawnUnitPose("Assets/Prefabs/Units/Warrior.prefab", showcase.transform, new Vector3(-3.12f, -0.95f, 0f), SteampunkArtGenerator.PlayerAether, true, 1);
            SpawnUnitPose("Assets/Prefabs/Units/Archer.prefab", showcase.transform, new Vector3(-2.35f, -1.75f, 0f), SteampunkArtGenerator.PlayerAether, false, 0);
            SpawnUnitPose("Assets/Prefabs/Units/Golem.prefab", showcase.transform, new Vector3(3.12f, -0.55f, 0f), SteampunkArtGenerator.PlayerAether, true, 1);
            SpawnUnitPose("Assets/Prefabs/Units/Drone.prefab", showcase.transform, new Vector3(2.25f, 0.75f, 0f), SteampunkArtGenerator.PlayerAether, false, 1);

            SpawnUnitPose("Assets/Prefabs/Units/Warrior.prefab", showcase.transform, new Vector3(-3.12f, 1.10f, 0f), SteampunkArtGenerator.AiCrimson, false, 0);
            SpawnUnitPose("Assets/Prefabs/Units/Archer.prefab", showcase.transform, new Vector3(-2.45f, 1.80f, 0f), SteampunkArtGenerator.AiCrimson, true, 1);
            SpawnUnitPose("Assets/Prefabs/Units/Golem.prefab", showcase.transform, new Vector3(3.12f, 1.45f, 0f), SteampunkArtGenerator.AiCrimson, false, 1);
            SpawnUnitPose("Assets/Prefabs/Units/Drone.prefab", showcase.transform, new Vector3(3.85f, 0.65f, 0f), SteampunkArtGenerator.AiCrimson, true, 1);

            foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>())
            {
                if (ps.main.playOnAwake) ps.Simulate(2.5f, true, true);
            }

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

            Object.DestroyImmediate(showcase);
            for (int i = 0; i < canvases.Length; i++)
            {
                canvases[i].renderMode = prevModes[i];
            }
        }

        private static void SpawnUnitPose(string prefabPath, Transform parent, Vector3 pos, Color teamCol, bool attackPose, int frame)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = pos;

            UnitSpriteAnimator anim = inst.GetComponent<UnitSpriteAnimator>();
            SpriteRenderer bodySr = inst.transform.Find("VisualRoot/Body")?.GetComponent<SpriteRenderer>();
            if (anim != null && bodySr != null)
            {
                Sprite[] arr = attackPose ? anim.AttackFrames : anim.WalkFrames;
                if (arr != null && frame < arr.Length && arr[frame] != null) bodySr.sprite = arr[frame];
            }

            Transform accent = inst.transform.Find("VisualRoot/TeamAccent");
            if (accent != null) accent.GetComponent<SpriteRenderer>().color = teamCol;
            Transform fill = inst.transform.Find("HealthBar/Fill");
            if (fill != null) fill.GetComponent<SpriteRenderer>().color = teamCol;
        }

        private static void DeleteAssetIfExists(string assetPath)
        {
            if (File.Exists(assetPath))
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
        }

        private static Texture2D ResizeBilinear(Texture2D src, int newW, int newH)
        {
            Texture2D dst = new Texture2D(newW, newH, TextureFormat.RGBA32, false);
            for (int y = 0; y < newH; y++)
            {
                float v = (y + 0.5f) / newH;
                for (int x = 0; x < newW; x++)
                {
                    float u = (x + 0.5f) / newW;
                    dst.SetPixel(x, y, src.GetPixelBilinear(u, v));
                }
            }
            dst.Apply();
            return dst;
        }

        private static void ConfigureSpriteImporter(string assetPath, float ppu, bool mipmaps)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.mipmapEnabled = mipmaps;
            importer.filterMode = mipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
            importer.anisoLevel = mipmaps ? 4 : 1;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static void SetSpriteArray(SerializedObject so, string propName, Sprite[] sprites)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null) return;
            prop.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }
    }
}
