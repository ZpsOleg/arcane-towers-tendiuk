using System.IO;
using ArcaneTowers.Audio;
using ArcaneTowers.Data;
using ArcaneTowers.Gameplay;
using ArcaneTowers.Systems;
using ArcaneTowers.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// Applies final Stage 9 polish cleanly directly to Unity assets, prefabs, and scenes:
    /// 1. Regenerates lush stereo Menu Overture + Battle March + upgraded Victory/Defeat/Draw + FireballCharge SFX.
    /// 2. Generates high-res 512x512 molten Fireball Gear Zone sprite and FireballGearZone.prefab.
    /// 3. Renames the 4 units/cards to cohesive Arcane Steampunk names and updates MainMenu HowToPlay text.
    /// 4. Wires new audio clips, FireballGearZone.prefab, and card BestFit into MainMenu.unity and BattleArena.unity.
    /// </summary>
    public static class Stage9FinalPolishApplier
    {
        private const string GearSpritePath = "Assets/Art/Sprites/Steampunk/FireballGearZone.png";
        private const string GearPrefabPath = "Assets/Prefabs/VFX/FireballGearZone.prefab";
        private const string SpriteMatPath = "Assets/Art/Materials/SteampunkSpriteUnlit.mat";
        private const string RingSpritePath = "Assets/Art/Sprites/Steampunk/SpellRing.png";
        private const string GlowSpritePath = "Assets/Art/Sprites/Steampunk/CircleGlow.png";

        [MenuItem("Arcane Towers/Apply Stage 9 Final Polish (Music, Names, Gear Fireball)")]
        public static void ApplyAll()
        {
            // 1. Generate upgraded stereo Menu & Battle music + FireballCharge + orchestral fanfares
            SteampunkAudioGenerator.GenerateAllAudio();

            // 2. Generate crisp 512x512 molten steampunk Fireball Gear sprite
            GenerateFireballGearSprite();

            // 3. Build FireballGearZone.prefab
            DelayedSpellZone gearPrefab = BuildFireballGearPrefab();

            // 4. Rename units & cards to Steampunk names
            ApplySteampunkUnitNames();

            // 5. Wire MainMenu.unity (Menu Overture + updated HowToPlay text)
            UpdateMainMenuScene();

            // 6. Wire BattleArena.unity (Battle March + FireballGearZone + preview sprite + BestFit card names)
            UpdateBattleArenaScene(gearPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArcaneTowers] Stage 9 Final Polish applied cleanly.");
        }

        private static void GenerateFireballGearSprite()
        {
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];

            float half = (size - 1) * 0.5f;
            const int teeth = 12;

            Color brassBright = new Color(1.00f, 0.84f, 0.42f, 1f);
            Color brassMid = new Color(0.92f, 0.56f, 0.16f, 1f);
            Color moltenCore = new Color(1.00f, 0.36f, 0.08f, 1f);
            Color darkBevel = new Color(0.42f, 0.16f, 0.06f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half; // -1..+1
                    float ny = (y - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);

                    Color col = new Color(0f, 0f, 0f, 0f);

                    if (r <= 1.0f)
                    {
                        // Soft molten interior glow (subtle so battlefield units stay readable underneath)
                        float fillAlpha = Mathf.SmoothStep(1.0f, 0.0f, Mathf.Clamp01((r - 0.84f) / 0.12f));
                        float radialGlow = Mathf.Lerp(0.18f, 0.07f, r);
                        col = new Color(moltenCore.r, moltenCore.g, moltenCore.b, fillAlpha * radialGlow);

                        // Outer 12-tooth chamfered clockwork gear rim (exact outer radius = 0.985)
                        float toothWave = Mathf.Cos(ang * teeth);
                        float toothProfile = Mathf.SmoothStep(-0.18f, 0.28f, toothWave);
                        float outerR = Mathf.Lerp(0.84f, 0.985f, toothProfile);
                        float innerRimR = 0.72f;

                        bool inGearRim = r <= outerR && r >= innerRimR;
                        // Anti-aliased edge factor for gear rim
                        float rimAlpha = SmoothBand(r, innerRimR, outerR, 0.015f);

                        // Inner arcane brass ring (r in 0.34..0.41)
                        float innerRingAlpha = SmoothBand(r, 0.34f, 0.41f, 0.014f);

                        // Central targeting hub ring (r in 0.10..0.15)
                        float hubAlpha = SmoothBand(r, 0.10f, 0.16f, 0.014f);

                        // 4 mechanical brass spokes connecting inner ring (0.39) to outer rim (0.74)
                        float spokeDist = Mathf.Min(Mathf.Abs(nx), Mathf.Abs(ny));
                        float spokeAlpha = (r >= 0.38f && r <= 0.74f)
                            ? Mathf.Clamp01((0.042f - spokeDist) / 0.012f)
                            : 0f;

                        // 4 diagonal thinner arcane crosshairs between hub (0.14) and inner ring (0.36)
                        float diag1 = Mathf.Abs(nx + ny) * 0.7071f;
                        float diag2 = Mathf.Abs(nx - ny) * 0.7071f;
                        float diagDist = Mathf.Min(diag1, diag2);
                        float diagAlpha = (r >= 0.14f && r <= 0.36f)
                            ? Mathf.Clamp01((0.022f - diagDist) / 0.010f)
                            : 0f;

                        // Rivets along outer rim (12 rivets between teeth)
                        float metalAlpha = Mathf.Max(rimAlpha, Mathf.Max(innerRingAlpha, Mathf.Max(hubAlpha, Mathf.Max(spokeAlpha, diagAlpha))));

                        if (metalAlpha > 0.001f)
                        {
                            // Directional metallic bevel shading (top-left highlight, bottom-right warm bronze)
                            float light = Mathf.Clamp01(0.55f + (-nx * 0.32f + ny * 0.38f));
                            Color metalCol = Color.Lerp(brassMid, brassBright, light);

                            // Glowing incandescent inner edge along the rim
                            if (inGearRim && (r < innerRimR + 0.032f || r > outerR - 0.025f))
                            {
                                metalCol = Color.Lerp(metalCol, darkBevel, 0.38f);
                            }

                            // 12 glowing amber rivets at r = 0.78
                            float rivetAng = (ang + Mathf.PI) / (Mathf.PI * 2f) * teeth;
                            float rivetFrac = Mathf.Abs((rivetAng - Mathf.Floor(rivetAng)) - 0.5f);
                            float rivetDist = Mathf.Sqrt((r - 0.78f) * (r - 0.78f) + (rivetFrac * 0.40f) * (rivetFrac * 0.40f));
                            if (rivetDist < 0.030f)
                            {
                                metalCol = Color.Lerp(metalCol, new Color(1f, 0.96f, 0.78f, 1f), 0.75f);
                            }

                            // Blend metal over interior molten glow
                            float outA = Mathf.Clamp01(col.a + metalAlpha * (1f - col.a));
                            if (outA > 0.001f)
                            {
                                col.r = (metalCol.r * metalAlpha + col.r * col.a * (1f - metalAlpha)) / outA;
                                col.g = (metalCol.g * metalAlpha + col.g * col.a * (1f - metalAlpha)) / outA;
                                col.b = (metalCol.b * metalAlpha + col.b * col.a * (1f - metalAlpha)) / outA;
                                col.a = outA;
                            }
                        }
                    }

                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            Directory.CreateDirectory(Path.GetDirectoryName(GearSpritePath));
            File.WriteAllBytes(GearSpritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(GearSpritePath, ImportAssetOptions.ForceUpdate);
            TextureImporter ti = AssetImporter.GetAtPath(GearSpritePath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = size; // Exact 1.0 world unit diameter -> scale = 2 * radius
                ti.mipmapEnabled = true;
                ti.filterMode = FilterMode.Trilinear;
                ti.anisoLevel = 4;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
        }

        private static float SmoothBand(float value, float min, float max, float feather)
        {
            float lo = Mathf.Clamp01((value - (min - feather)) / (2f * feather));
            float hi = Mathf.Clamp01(((max + feather) - value) / (2f * feather));
            return Mathf.Min(lo, hi);
        }

        private static DelayedSpellZone BuildFireballGearPrefab()
        {
            Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteMatPath);
            Sprite gearSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GearSpritePath);
            Sprite glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GlowSpritePath);
            if (glowSprite == null) glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RingSpritePath);

            GameObject root = new GameObject("FireballGearZone");
            DelayedSpellZone zone = root.AddComponent<DelayedSpellZone>();

            // Inner expanding molten fill
            GameObject fillGo = new GameObject("InnerChargeFill");
            fillGo.transform.SetParent(root.transform, false);
            SpriteRenderer fillSr = fillGo.AddComponent<SpriteRenderer>();
            fillSr.sprite = glowSprite != null ? glowSprite : gearSprite;
            if (spriteMat != null) fillSr.sharedMaterial = spriteMat;
            fillSr.sortingOrder = 21;
            fillSr.color = new Color(1f, 0.42f, 0.10f, 0.25f);

            // Outer spinning brass gear rim
            GameObject gearGo = new GameObject("GearVisual");
            gearGo.transform.SetParent(root.transform, false);
            SpriteRenderer gearSr = gearGo.AddComponent<SpriteRenderer>();
            gearSr.sprite = gearSprite;
            if (spriteMat != null) gearSr.sharedMaterial = spriteMat;
            gearSr.sortingOrder = 22;

            // Sizzling charge spark ParticleSystem
            GameObject sparkGo = new GameObject("ChargeSparks");
            sparkGo.transform.SetParent(root.transform, false);
            ParticleSystem ps = sparkGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1.6f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.90f, 0.35f, 1f),
                new Color(1f, 0.35f, 0.08f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;

            var emission = ps.emission;
            emission.rateOverTime = 26f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.42f;
            shape.radiusThickness = 0.35f;

            var psr = sparkGo.GetComponent<ParticleSystemRenderer>();
            psr.sortingOrder = 23;
            Material pMat = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
            if (glowSprite != null) pMat.mainTexture = glowSprite.texture;
            string pMatPath = "Assets/Art/Materials/FireballChargeSparks.mat";
            AssetDatabase.CreateAsset(pMat, pMatPath);
            psr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(pMatPath);

            SetSerializedField(zone, "gearRenderer", gearSr);
            SetSerializedField(zone, "innerFillRenderer", fillSr);
            SetSerializedField(zone, "chargeSparks", ps);

            Directory.CreateDirectory(Path.GetDirectoryName(GearPrefabPath));
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, GearPrefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<DelayedSpellZone>();
        }

        private static void ApplySteampunkUnitNames()
        {
            RenameUnitAndCard("Assets/ScriptableObjects/Units/Unit_Warrior.asset",
                              "Assets/ScriptableObjects/Cards/Card_Warrior.asset",
                              "Паровий Лицар");
            RenameUnitAndCard("Assets/ScriptableObjects/Units/Unit_Archer.asset",
                              "Assets/ScriptableObjects/Cards/Card_Archer.asset",
                              "Ефірний Стрілець");
            RenameUnitAndCard("Assets/ScriptableObjects/Units/Unit_Golem.asset",
                              "Assets/ScriptableObjects/Cards/Card_Golem.asset",
                              "Паровий Колос");
            RenameUnitAndCard("Assets/ScriptableObjects/Units/Unit_Drone.asset",
                              "Assets/ScriptableObjects/Cards/Card_Drone.asset",
                              "Автоматон-Дрон");
        }

        private static void RenameUnitAndCard(string unitPath, string cardPath, string newDisplayName)
        {
            UnitData u = AssetDatabase.LoadAssetAtPath<UnitData>(unitPath);
            if (u != null)
            {
                u.displayName = newDisplayName;
                EditorUtility.SetDirty(u);
            }

            CardData c = AssetDatabase.LoadAssetAtPath<CardData>(cardPath);
            if (c != null)
            {
                c.displayName = newDisplayName;
                EditorUtility.SetDirty(c);
            }
        }

        private static void UpdateMainMenuScene()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);

            AudioManager am = Object.FindAnyObjectByType<AudioManager>();
            if (am != null)
            {
                SetSerializedField(am, "backgroundMusic", SteampunkAudioGenerator.LoadMusic("ClockworkAether_Menu.wav"));
                SetSerializedField(am, "fireballChargeClip", SteampunkAudioGenerator.LoadSfx("SFX_FireballCharge.wav"));
                SetSerializedField(am, "victoryClip", SteampunkAudioGenerator.LoadSfx("SFX_Victory.wav"));
                SetSerializedField(am, "defeatClip", SteampunkAudioGenerator.LoadSfx("SFX_Defeat.wav"));
                SetSerializedField(am, "drawClip", SteampunkAudioGenerator.LoadSfx("SFX_Draw.wav"));
                EditorUtility.SetDirty(am);
            }

            // Update HowToPlayPanel unit names & Fireball gear delay description
            Text[] texts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include);
            foreach (Text t in texts)
            {
                if (t.name == "HowBody")
                {
                    t.text =
                        "• МЕТА: Знищ ворожу Реакторну Фортецю (3000 HP) за 4 хвилини.\n" +
                        "   При завершенні часу перемагає той, хто знищив більше башт (або має більше HP).\n\n" +
                        "• ЕНЕРГІЯ (ЕФІР): Старт 5 / Макс 10. Перші 3 хв +0.5/с, остання хвилина x2 (+1/с).\n\n" +
                        "• ВІЙСЬКА (лише у 2 синіх зонах твоєї половини):\n" +
                        "   — Паровий Лицар (3): ближній бій по наземних цілях і будівлях.\n" +
                        "   — Ефірний Стрілець (3): дальній бій по наземних і повітряних цілях.\n" +
                        "   — Паровий Колос (5): важкий танк, атакує виключно споруди.\n" +
                        "   — Автоматон-Дрон (4): літає над розломом; Лицар і Колос не б'ють його.\n\n" +
                        "• ЗАКЛИНАННЯ (у будь-якій точці арени):\n" +
                        "   — Вогняна куля (4): обертова шестерня вибухає через 1.5 с по ворогах і спорудах.\n" +
                        "   — Лікування (3): миттєво відновлює HP союзним військам у радіусі.\n\n" +
                        "• КЕРУВАННЯ: Клік по карті або клавіші 1–4, клік по арені. ПКМ / Esc — скасувати.";
                    EditorUtility.SetDirty(t);
                }
            }

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        private static void UpdateBattleArenaScene(DelayedSpellZone gearPrefab)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/BattleArena.unity", OpenSceneMode.Single);

            // Re-load assets after OpenScene so references serialize cleanly
            DelayedSpellZone loadedGearPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GearPrefabPath)?.GetComponent<DelayedSpellZone>();
            Sprite gearSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GearSpritePath);
            Sprite ringSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RingSpritePath);

            AudioManager am = Object.FindAnyObjectByType<AudioManager>();
            if (am != null)
            {
                SetSerializedField(am, "backgroundMusic", SteampunkAudioGenerator.LoadMusic("ClockworkAether_Battle.wav"));
                SetSerializedField(am, "fireballChargeClip", SteampunkAudioGenerator.LoadSfx("SFX_FireballCharge.wav"));
                SetSerializedField(am, "fireballClip", SteampunkAudioGenerator.LoadSfx("SFX_Fireball.wav"));
                SetSerializedField(am, "victoryClip", SteampunkAudioGenerator.LoadSfx("SFX_Victory.wav"));
                SetSerializedField(am, "defeatClip", SteampunkAudioGenerator.LoadSfx("SFX_Defeat.wav"));
                SetSerializedField(am, "drawClip", SteampunkAudioGenerator.LoadSfx("SFX_Draw.wav"));
                EditorUtility.SetDirty(am);
            }

            SpellCaster caster = Object.FindAnyObjectByType<SpellCaster>();
            if (caster != null && loadedGearPrefab != null)
            {
                SetSerializedField(caster, "delayedFireballZonePrefab", loadedGearPrefab);
                EditorUtility.SetDirty(caster);
            }

            PlayerInputController input = Object.FindAnyObjectByType<PlayerInputController>();
            if (input != null)
            {
                if (ringSprite != null) SetSerializedField(input, "defaultPreviewSprite", ringSprite);
                if (gearSprite != null) SetSerializedField(input, "fireballPreviewSprite", gearSprite);
                EditorUtility.SetDirty(input);
            }

            // Enable BestFit on CardView name labels so longer steampunk names never clip
            CardView[] cardViews = Object.FindObjectsByType<CardView>(FindObjectsInactive.Include);
            foreach (CardView cv in cardViews)
            {
                SerializedObject so = new SerializedObject(cv);
                SerializedProperty nameProp = so.FindProperty("nameText");
                if (nameProp != null && nameProp.objectReferenceValue is Text nameText)
                {
                    nameText.resizeTextForBestFit = true;
                    nameText.resizeTextMinSize = 14;
                    nameText.resizeTextMaxSize = 22;
                    EditorUtility.SetDirty(nameText);
                }
            }

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        private static void SetSerializedField(Object target, string fieldName, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
