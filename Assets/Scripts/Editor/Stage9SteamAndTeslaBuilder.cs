using System.IO;
using ArcaneTowers.Audio;
using ArcaneTowers.Data;
using ArcaneTowers.Gameplay;
using ArcaneTowers.Systems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// Applies the final user adjustments inside Unity Editor:
    /// 1. Battle music without lead instrument (Menu & Victory/Defeat keep fixed lead) + Tesla SFX.
    /// 2. Reworks Fireball -> "Паровий двигун" (radius 1.26, neutral heat-up gear sprite, new illustrated card art).
    /// 3. Creates new spell "Тесла імпульс" (radius 1.134, 1.0s turquoise charge, 20% max-HP dmg to units + 2s stun to units & towers)
    ///    with illustrated card art, adds it to DefaultDeck (7 cards), and wires audio + HowToPlay text in both scenes.
    /// </summary>
    public static class Stage9SteamAndTeslaBuilder
    {
        private const string ArtifactDir = @"C:\Users\8rabo\.gemini\antigravity\brain\7973ae6b-9d1a-4b96-a68c-4b7936c0a8f1";
        private const string SteamEngineSourceArt = "steam_engine_spell_card_1797936644441.jpg";
        private const string TeslaPulseSourceArt = "tesla_pulse_card_art_1797936646136.jpg";

        private const string SteamCardArtPath = "Assets/Art/Illustrated/CardArt_SteamEngine.png";
        private const string TeslaCardArtPath = "Assets/Art/Illustrated/CardArt_TeslaPulse.png";
        private const string GearSpritePath = "Assets/Art/Sprites/Steampunk/FireballGearZone.png";

        private const string FireballSpellPath = "Assets/ScriptableObjects/Spells/Spell_Fireball.asset";
        private const string FireballCardPath = "Assets/ScriptableObjects/Cards/Card_Fireball.asset";
        private const string TeslaSpellPath = "Assets/ScriptableObjects/Spells/Spell_TeslaPulse.asset";
        private const string TeslaCardPath = "Assets/ScriptableObjects/Cards/Card_TeslaPulse.asset";
        private const string DefaultDeckPath = "Assets/ScriptableObjects/Cards/DefaultDeck.asset";

        [MenuItem("Arcane Towers/Apply Steam Engine + Tesla Pulse Update")]
        public static void ApplyAll()
        {
            // 1. Regenerate Battle music (lead removed) + Tesla Pulse SFX
            SteampunkAudioGenerator.GenerateFinalMusicAndTeslaSfx();

            // 2. Regenerate neutral silver-white shaded Gear sprite so Light Gray -> Orange -> Red AND Turquoise tint cleanly!
            GenerateNeutralGearSprite();

            // 3. Import the 2 new illustrated card artworks cleanly as PNG Sprites
            Sprite steamCardSprite = ImportCardArt(Path.Combine(ArtifactDir, SteamEngineSourceArt), SteamCardArtPath);
            Sprite teslaCardSprite = ImportCardArt(Path.Combine(ArtifactDir, TeslaPulseSourceArt), TeslaCardArtPath);

            // 4. Update Fireball -> "Паровий двигун" (radius 1.05 * 1.20 = 1.26, new art)
            SpellData steamSpell = AssetDatabase.LoadAssetAtPath<SpellData>(FireballSpellPath);
            if (steamSpell != null)
            {
                steamSpell.displayName = "Паровий двигун";
                steamSpell.radius = 1.26f;
                steamSpell.castDelay = 1.5f;
                steamSpell.effectValue = 260f;
                steamSpell.affectsBuildings = true;
                steamSpell.effectColor = new Color(1.0f, 0.45f, 0.14f, 1f);
                if (steamCardSprite != null) steamSpell.icon = steamCardSprite;
                EditorUtility.SetDirty(steamSpell);
            }

            CardData steamCard = AssetDatabase.LoadAssetAtPath<CardData>(FireballCardPath);
            if (steamCard != null)
            {
                steamCard.displayName = "Паровий двигун";
                if (steamCardSprite != null) steamCard.icon = steamCardSprite;
                EditorUtility.SetDirty(steamCard);
            }

            // 5. Create/Update "Тесла імпульс" SpellData & CardData (radius 1.26 * 0.90 = 1.134, 1.0s delay, turquoise, 20% maxHP + 2s stun)
            SpellData teslaSpell = AssetDatabase.LoadAssetAtPath<SpellData>(TeslaSpellPath);
            if (teslaSpell == null)
            {
                teslaSpell = ScriptableObject.CreateInstance<SpellData>();
                AssetDatabase.CreateAsset(teslaSpell, TeslaSpellPath);
            }
            teslaSpell.spellId = "tesla_pulse";
            teslaSpell.displayName = "Тесла імпульс";
            teslaSpell.effectType = SpellEffectType.TeslaPulse;
            teslaSpell.radius = 1.134f; // 10% smaller than Steam Engine (1.26 * 0.90)
            teslaSpell.effectValue = 0f;
            teslaSpell.percentMaxHealthDamage = 0.20f;
            teslaSpell.stunDuration = 2.0f;
            teslaSpell.castDelay = 1.0f;
            teslaSpell.affectsBuildings = true;
            teslaSpell.effectColor = new Color(0.10f, 0.94f, 0.90f, 1f);
            if (teslaCardSprite != null) teslaSpell.icon = teslaCardSprite;
            EditorUtility.SetDirty(teslaSpell);

            CardData teslaCard = AssetDatabase.LoadAssetAtPath<CardData>(TeslaCardPath);
            if (teslaCard == null)
            {
                teslaCard = ScriptableObject.CreateInstance<CardData>();
                AssetDatabase.CreateAsset(teslaCard, TeslaCardPath);
            }
            teslaCard.cardId = "card_tesla_pulse";
            teslaCard.displayName = "Тесла імпульс";
            teslaCard.cardType = CardType.Spell;
            teslaCard.energyCost = 4;
            teslaCard.unitData = null;
            teslaCard.spellData = teslaSpell;
            if (teslaCardSprite != null) teslaCard.icon = teslaCardSprite;
            EditorUtility.SetDirty(teslaCard);

            // 6. Add Card_TeslaPulse to DefaultDeck (if not already present)
            DeckConfig deck = AssetDatabase.LoadAssetAtPath<DeckConfig>(DefaultDeckPath);
            if (deck != null)
            {
                bool alreadyPresent = false;
                if (deck.cards != null)
                {
                    foreach (CardData c in deck.cards)
                    {
                        if (c == teslaCard) { alreadyPresent = true; break; }
                    }
                }

                if (!alreadyPresent)
                {
                    int oldLen = deck.cards != null ? deck.cards.Length : 0;
                    CardData[] updated = new CardData[oldLen + 1];
                    for (int i = 0; i < oldLen; i++) updated[i] = deck.cards[i];
                    updated[oldLen] = teslaCard;
                    deck.cards = updated;
                    EditorUtility.SetDirty(deck);
                }
            }

            // 7. Wire Tesla SFX & updated HowToPlay text in MainMenu.unity and BattleArena.unity
            WireScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArcaneTowers] Applied Steam Engine rework, Tesla Pulse spell, and Battle music update cleanly.");
        }

        private static Sprite ImportCardArt(string srcJpgPath, string destPngPath)
        {
            if (!File.Exists(srcJpgPath))
            {
                Debug.LogWarning($"[ArcaneTowers] Missing generated art at {srcJpgPath}");
                return AssetDatabase.LoadAssetAtPath<Sprite>(destPngPath);
            }

            byte[] jpgBytes = File.ReadAllBytes(srcJpgPath);
            Texture2D srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            srcTex.LoadImage(jpgBytes);

            // Resize cleanly to 512x512 PNG matching other CardArt_*.png
            RenderTexture rt = RenderTexture.GetTemporary(512, 512, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(srcTex, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D resized = new Texture2D(512, 512, TextureFormat.RGBA32, false);
            resized.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
            resized.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(srcTex);

            Directory.CreateDirectory(Path.GetDirectoryName(destPngPath));
            File.WriteAllBytes(destPngPath, resized.EncodeToPNG());
            Object.DestroyImmediate(resized);

            AssetDatabase.ImportAsset(destPngPath, ImportAssetOptions.ForceUpdate);
            TextureImporter ti = AssetImporter.GetAtPath(destPngPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100f;
                ti.mipmapEnabled = false;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(destPngPath);
        }

        /// <summary>
        /// Generates a crisp neutral bright-silver shaded 12-tooth gear sprite (512x512, PPU=512)
        /// so SpriteRenderer.color tints accurately to Light Gray -> Orange -> Red (Steam Engine)
        /// AND vivid Turquoise (Tesla Pulse).
        /// </summary>
        private static void GenerateNeutralGearSprite()
        {
            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];

            float half = (size - 1) * 0.5f;
            const int teeth = 12;

            Color brightMetal = new Color(1.00f, 1.00f, 1.00f, 1f);
            Color midMetal = new Color(0.80f, 0.80f, 0.82f, 1f);
            Color darkBevel = new Color(0.45f, 0.46f, 0.48f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);

                    Color col = new Color(0f, 0f, 0f, 0f);

                    if (r <= 1.0f)
                    {
                        float fillAlpha = Mathf.SmoothStep(1.0f, 0.0f, Mathf.Clamp01((r - 0.84f) / 0.12f));
                        float radialGlow = Mathf.Lerp(0.18f, 0.08f, r);
                        col = new Color(1f, 1f, 1f, fillAlpha * radialGlow);

                        float toothWave = Mathf.Cos(ang * teeth);
                        float toothProfile = Mathf.SmoothStep(-0.18f, 0.28f, toothWave);
                        float outerR = Mathf.Lerp(0.84f, 0.985f, toothProfile);
                        float innerRimR = 0.72f;

                        bool inGearRim = r <= outerR && r >= innerRimR;
                        float rimAlpha = SmoothBand(r, innerRimR, outerR, 0.015f);
                        float innerRingAlpha = SmoothBand(r, 0.34f, 0.41f, 0.014f);
                        float hubAlpha = SmoothBand(r, 0.10f, 0.16f, 0.014f);

                        float spokeDist = Mathf.Min(Mathf.Abs(nx), Mathf.Abs(ny));
                        float spokeAlpha = (r >= 0.38f && r <= 0.74f)
                            ? Mathf.Clamp01((0.042f - spokeDist) / 0.012f)
                            : 0f;

                        float diag1 = Mathf.Abs(nx + ny) * 0.7071f;
                        float diag2 = Mathf.Abs(nx - ny) * 0.7071f;
                        float diagDist = Mathf.Min(diag1, diag2);
                        float diagAlpha = (r >= 0.14f && r <= 0.36f)
                            ? Mathf.Clamp01((0.022f - diagDist) / 0.010f)
                            : 0f;

                        float metalAlpha = Mathf.Max(rimAlpha, Mathf.Max(innerRingAlpha, Mathf.Max(hubAlpha, Mathf.Max(spokeAlpha, diagAlpha))));
                        if (metalAlpha > 0.001f)
                        {
                            float light = Mathf.Clamp01(0.55f + (-nx * 0.32f + ny * 0.38f));
                            Color metalCol = Color.Lerp(midMetal, brightMetal, light);
                            if (inGearRim && (r < innerRimR + 0.032f || r > outerR - 0.025f))
                            {
                                metalCol = Color.Lerp(metalCol, darkBevel, 0.42f);
                            }

                            float rivetAng = (ang + Mathf.PI) / (Mathf.PI * 2f) * teeth;
                            float rivetFrac = Mathf.Abs((rivetAng - Mathf.Floor(rivetAng)) - 0.5f);
                            float rivetDist = Mathf.Sqrt((r - 0.78f) * (r - 0.78f) + (rivetFrac * 0.40f) * (rivetFrac * 0.40f));
                            if (rivetDist < 0.030f)
                            {
                                metalCol = Color.white;
                            }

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
                ti.spritePixelsPerUnit = size;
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

        private static void WireScenes()
        {
            // MainMenu
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            AudioManager menuAm = Object.FindAnyObjectByType<AudioManager>();
            if (menuAm != null)
            {
                SetSerializedField(menuAm, "teslaChargeClip", SteampunkAudioGenerator.LoadSfx("SFX_TeslaCharge.wav"));
                SetSerializedField(menuAm, "teslaPulseClip", SteampunkAudioGenerator.LoadSfx("SFX_TeslaPulse.wav"));
                EditorUtility.SetDirty(menuAm);
            }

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
                        "   — Паровий двигун (4): шестерня розігрівається 1.5 с і вибухає по ворогах і баштах.\n" +
                        "   — Тесла імпульс (4): бірюзовий заряд 1 с; знімає 20% макс. HP юнітам і паралізує юнітів та башти на 2 с.\n" +
                        "   — Лікування (3): миттєво відновлює HP союзним військам у радіусі.\n\n" +
                        "• КЕРУВАННЯ: Клік по карті або клавіші 1–4, клік по арені. ПКМ / Esc — скасувати.";
                    EditorUtility.SetDirty(t);
                }
            }
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            // BattleArena
            EditorSceneManager.OpenScene("Assets/Scenes/BattleArena.unity", OpenSceneMode.Single);
            AudioManager battleAm = Object.FindAnyObjectByType<AudioManager>();
            if (battleAm != null)
            {
                SetSerializedField(battleAm, "backgroundMusic", SteampunkAudioGenerator.LoadMusic("ClockworkAether_Battle.wav"));
                SetSerializedField(battleAm, "teslaChargeClip", SteampunkAudioGenerator.LoadSfx("SFX_TeslaCharge.wav"));
                SetSerializedField(battleAm, "teslaPulseClip", SteampunkAudioGenerator.LoadSfx("SFX_TeslaPulse.wav"));
                EditorUtility.SetDirty(battleAm);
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
