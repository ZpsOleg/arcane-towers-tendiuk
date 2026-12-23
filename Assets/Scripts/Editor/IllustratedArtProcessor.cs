using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// Imports generated AAA Arcane Steampunk illustrations into Assets/Art/Illustrated/:
    /// - Full-bleed art (MainMenu_KeyArt, BattleArena_Map, SidePanel_BG, 6 Card Portraits)
    /// - Chroma-keyed transparent 2.5D building cutouts (Fortresses & Towers) with green-spill suppression
    /// - Beveled brass-medallion Unit Tokens created from the illustrated character portraits for crisp battlefield detail
    /// </summary>
    public static class IllustratedArtProcessor
    {
        public const string OutputDir = "Assets/Art/Illustrated";

        private static string ArtifactDir => Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
            ".gemini", "antigravity", "brain", "7973ae6b-9d1a-4b96-a68c-4b7936c0a8f1");

        public static void ProcessAllIllustratedArt()
        {
            Directory.CreateDirectory(OutputDir);

            // 1. Full-bleed illustrations
            CopyAndImportSprite("mainmenu_keyart_1797771731322.jpg", "MainMenu_KeyArt.png", 100f, false);
            CopyAndImportSprite("battlearena_map_1797771738330.jpg", "BattleArena_Map.png", 100f, true);
            CopyAndImportSprite("sidepanel_bg_1797771728254.jpg", "SidePanel_BG.png", 100f, false);

            // 2. 6 Full-Art Card Portraits
            CopyAndImportSprite("clockwork_brass_guardian_1797771776992.jpg", "CardArt_Warrior.png", 100f, false);
            CopyAndImportSprite("cardart_archer_1797771730715.jpg", "CardArt_Archer.png", 100f, false);
            CopyAndImportSprite("steam_boiler_colossus_portrait_1797771772123.jpg", "CardArt_Golem.png", 100f, false);
            CopyAndImportSprite("aether_clockwork_drone_1797771773747.jpg", "CardArt_Drone.png", 100f, false);
            CopyAndImportSprite("fireball_incendiary_steam_blast_1797771774566.jpg", "CardArt_Fireball.png", 100f, false);
            CopyAndImportSprite("cardart_heal_1797771729439.jpg", "CardArt_Heal.png", 100f, false);

            // 3. 4 Chroma-Keyed 2.5D Buildings (clean alpha + green-spill removal + tight crop)
            ProcessChromaKeyCutout("player_main_fortress_citadel_1797771827089.jpg", "Fortress_Player.png", 256f);
            ProcessChromaKeyCutout("enemy_citadel_fortress_sprite_v2_1797771848871.jpg", "Fortress_AI.png", 256f);
            ProcessChromaKeyCutout("player_defense_tesla_tower_1797771827494.jpg", "Tower_Player.png", 256f);
            ProcessChromaKeyCutout("enemy_ai_defense_tesla_tower_1797771825121.jpg", "Tower_AI.png", 256f);

            // 4. 4 Illustrated Brass-Medallion Unit Tokens (from our AAA character portraits)
            BuildUnitToken("clockwork_brass_guardian_1797771776992.jpg", "UnitToken_Warrior.png", 0.50f, 0.62f, 0.72f);
            BuildUnitToken("cardart_archer_1797771730715.jpg", "UnitToken_Archer.png", 0.45f, 0.65f, 0.68f);
            BuildUnitToken("steam_boiler_colossus_portrait_1797771772123.jpg", "UnitToken_Golem.png", 0.50f, 0.58f, 0.76f);
            BuildUnitToken("aether_clockwork_drone_1797771773747.jpg", "UnitToken_Drone.png", 0.52f, 0.54f, 0.78f);

            AssetDatabase.Refresh();
            Debug.Log("[ArcaneTowers] Processed all illustrated Arcane Steampunk assets.");
        }

        public static Sprite Load(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{OutputDir}/{fileName}");
        }

        private static void CopyAndImportSprite(string sourceFileName, string destFileName, float ppu, bool mipmaps)
        {
            string srcPath = Path.Combine(ArtifactDir, sourceFileName);
            if (!File.Exists(srcPath))
            {
                Debug.LogError($"[ArcaneTowers] Missing generated art: {srcPath}");
                return;
            }

            byte[] bytes = File.ReadAllBytes(srcPath);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(bytes);

            string dstPath = Path.Combine(OutputDir, destFileName);
            File.WriteAllBytes(dstPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            ConfigureImporter(dstPath, ppu, mipmaps);
        }

        private static void ProcessChromaKeyCutout(string sourceFileName, string destFileName, float ppu)
        {
            string srcPath = Path.Combine(ArtifactDir, sourceFileName);
            if (!File.Exists(srcPath))
            {
                Debug.LogError($"[ArcaneTowers] Missing generated building art: {srcPath}");
                return;
            }

            byte[] bytes = File.ReadAllBytes(srcPath);
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(bytes);

            int w = src.width;
            int h = src.height;
            Color[] pixels = src.GetPixels();

            int minX = w, maxX = 0, minY = h, maxY = 0;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    Color c = pixels[idx];

                    // Green-screen excess metric: pure neon green has g >> max(r, b)
                    float maxRB = Mathf.Max(c.r, c.b);
                    float greenExcess = c.g - maxRB;

                    float alpha;
                    if (greenExcess > 0.24f && c.g > 0.35f)
                    {
                        alpha = 0f;
                    }
                    else if (greenExcess > 0.06f && c.g > 0.25f)
                    {
                        // Smooth anti-aliased edge transition
                        alpha = 1f - Mathf.Clamp01((greenExcess - 0.06f) / 0.18f);
                        // Despill green fringe cleanly
                        c.g = Mathf.Min(c.g, maxRB + 0.03f);
                    }
                    else
                    {
                        alpha = 1f;
                        // Subtle despill on faint green reflection pixels
                        if (greenExcess > 0.02f)
                        {
                            c.g = Mathf.Lerp(c.g, maxRB, 0.5f);
                        }
                    }

                    c.a = alpha;
                    pixels[idx] = c;

                    if (alpha > 0.18f)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            // Tight crop to square with small breathing margin so sprites scale consistently
            int pad = 12;
            minX = Mathf.Max(0, minX - pad);
            minY = Mathf.Max(0, minY - pad);
            maxX = Mathf.Min(w - 1, maxX + pad);
            maxY = Mathf.Min(h - 1, maxY + pad);

            int cw = Mathf.Max(32, maxX - minX + 1);
            int ch = Mathf.Max(32, maxY - minY + 1);
            int side = Mathf.Max(cw, ch);

            Texture2D cropped = new Texture2D(side, side, TextureFormat.RGBA32, false);
            Color[] outPixels = new Color[side * side];
            int offX = (side - cw) / 2;
            int offY = (side - ch) / 2;

            for (int y = 0; y < ch; y++)
            {
                for (int x = 0; x < cw; x++)
                {
                    outPixels[(y + offY) * side + (x + offX)] = pixels[(minY + y) * w + (minX + x)];
                }
            }

            cropped.SetPixels(outPixels);
            cropped.Apply();

            // Downsample nicely to 512x512 for crisp uniform PPU
            Texture2D finalTex = ResizeBilinear(cropped, 512, 512);
            Object.DestroyImmediate(src);
            Object.DestroyImmediate(cropped);

            string dstPath = Path.Combine(OutputDir, destFileName);
            File.WriteAllBytes(dstPath, finalTex.EncodeToPNG());
            Object.DestroyImmediate(finalTex);

            ConfigureImporter(dstPath, ppu, true);
        }

        private static void BuildUnitToken(string sourceFileName, string destFileName, float focusX, float focusY, float cropFrac)
        {
            string srcPath = Path.Combine(ArtifactDir, sourceFileName);
            if (!File.Exists(srcPath))
            {
                Debug.LogError($"[ArcaneTowers] Missing card art for unit token: {srcPath}");
                return;
            }

            byte[] bytes = File.ReadAllBytes(srcPath);
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(bytes);

            int outSize = 256;
            Texture2D token = new Texture2D(outSize, outSize, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(outSize * 0.5f, outSize * 0.5f);
            float outerR = outSize * 0.485f;
            float ringInnerR = outSize * 0.415f;

            for (int y = 0; y < outSize; y++)
            {
                for (int x = 0; x < outSize; x++)
                {
                    Vector2 rel = new Vector2(x, y) - c;
                    float dist = rel.magnitude;
                    if (dist > outerR + 2f)
                    {
                        token.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float outerA = Mathf.Clamp01((outerR - dist) / 2f + 0.5f);

                    if (dist <= ringInnerR)
                    {
                        // Sample cropped hero portrait inside circular medallion
                        float u = focusX + (rel.x / ringInnerR) * (cropFrac * 0.5f);
                        float v = focusY + (rel.y / ringInnerR) * (cropFrac * 0.5f);
                        Color sample = src.GetPixelBilinear(Mathf.Clamp01(u), Mathf.Clamp01(v));

                        // Subtle inner bezel vignette
                        float rim = Mathf.Clamp01((dist - ringInnerR * 0.80f) / (ringInnerR * 0.20f));
                        sample = Color.Lerp(sample, SteampunkArtGenerator.SlateDeep, rim * 0.38f);
                        sample.a = 1f;
                        token.SetPixel(x, y, sample);
                    }
                    else
                    {
                        // Ornate beveled hammered-brass medallion ring
                        Vector2 n = rel / Mathf.Max(1f, outerR);
                        float light = Mathf.Clamp01(Vector2.Dot(n, new Vector2(-0.55f, 0.83f)) * 0.5f + 0.5f);
                        Color brass = light > 0.5f
                            ? Color.Lerp(SteampunkArtGenerator.BrassGold, SteampunkArtGenerator.BrassHighlight, (light - 0.5f) * 2f)
                            : Color.Lerp(SteampunkArtGenerator.BrassDark, SteampunkArtGenerator.BrassGold, light * 2f);

                        if (outerR - dist < 3f || dist - ringInnerR < 3f)
                        {
                            brass = Color.Lerp(brass, SteampunkArtGenerator.SlateDeep, 0.65f);
                        }

                        // 8 tiny decorative rivets around the medallion rim
                        float ang = Mathf.Atan2(rel.y, rel.x);
                        float midR = (outerR + ringInnerR) * 0.5f;
                        float stepAng = Mathf.Round(ang / (Mathf.PI * 0.25f)) * (Mathf.PI * 0.25f);
                        Vector2 rivetPos = new Vector2(Mathf.Cos(stepAng), Mathf.Sin(stepAng)) * midR;
                        if (Vector2.Distance(rel, rivetPos) < 4.5f)
                        {
                            brass = Color.Lerp(brass, SteampunkArtGenerator.BrassHighlight, 0.7f);
                        }

                        token.SetPixel(x, y, new Color(brass.r, brass.g, brass.b, outerA));
                    }
                }
            }

            token.Apply();
            Object.DestroyImmediate(src);

            string dstPath = Path.Combine(OutputDir, destFileName);
            File.WriteAllBytes(dstPath, token.EncodeToPNG());
            Object.DestroyImmediate(token);

            ConfigureImporter(dstPath, 256f, true);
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

        private static void ConfigureImporter(string assetPath, float ppu, bool mipmaps)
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
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }
    }
}
