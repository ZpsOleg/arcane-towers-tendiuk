using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// High-resolution, SDF anti-aliased, directionally lit 2D sprite generator for the
    /// "Clockwork Aether" (Arcane Steampunk / Brass & Aether 2D) visual direction.
    /// Produces crisp mipmapped world sprites and sharp 9-sliced UI textures with zero jagged edges.
    /// </summary>
    public static class SteampunkArtGenerator
    {
        public const string OutputDir = "Assets/Art/Sprites/Steampunk";

        // Approved Palette: "Годинниковий Ефір" (Arcane Steampunk / Brass & Aether)
        public static readonly Color SlateDeep = Hex("#191C2B");
        public static readonly Color SlateDark = Hex("#26293D");
        public static readonly Color SlateMid = Hex("#3D405B");
        public static readonly Color SlateLight = Hex("#6C6F7F");
        public static readonly Color CopperRoad = Hex("#B08968");
        public static readonly Color CopperDark = Hex("#6E4B32");
        public static readonly Color CopperLight = Hex("#D4AF8A");
        public static readonly Color BrassGold = Hex("#E0B05C");
        public static readonly Color BrassHighlight = Hex("#FCE2A6");
        public static readonly Color BrassDark = Hex("#8C6226");
        public static readonly Color PlayerAether = Hex("#00B4D8");
        public static readonly Color PlayerAetherGlow = Hex("#90E0EF");
        public static readonly Color AiCrimson = Hex("#E63946");
        public static readonly Color AiCrimsonGlow = Hex("#FF8FA3");
        public static readonly Color AiSteel = Hex("#4A2545");

        public static void GenerateAllSprites()
        {
            Directory.CreateDirectory(OutputDir);

            // World / Environment sprites (high-res + Trilinear + Mipmaps for silky-smooth scaling)
            SaveSprite("SolidWhite.png", MakeSolid(16, 16, Color.white), 16f, false, false);
            SaveSprite("SkyCloudBackdrop.png", MakeSkyBackdrop(512, 512), 64f, false, true);
            SaveSprite("ArenaStoneTile.png", MakeStoneFloor(512, 512), 128f, false, true);
            SaveSprite("LaneCopperRail.png", MakeCopperLane(256, 512), 128f, false, true);
            SaveSprite("AetherChasm.png", MakeAetherChasm(512, 256), 128f, false, true);
            SaveSprite("BrassBridge.png", MakeBrassBridge(384, 384), 128f, false, true);
            SaveSprite("SpawnZoneFrame.png", MakeSpawnZoneFrame(256, 128), 64f, true, false);

            // Buildings & animated sub-parts
            SaveSprite("MainFortress_Intact.png", MakeMainFortress(512, 512), 256f, false, true);
            SaveSprite("FortressGearRing.png", MakeGearRingSprite(512, 512, 12, 0.46f, 0.39f, 0.33f), 256f, false, true);
            SaveSprite("DefenseTower_Intact.png", MakeDefenseTower(384, 384), 256f, false, true);
            SaveSprite("TowerGearRing.png", MakeGearRingSprite(384, 384, 8, 0.46f, 0.38f, 0.31f), 256f, false, true);
            SaveSprite("TurretCoil.png", MakeTurretCoil(192, 192), 256f, false, true);
            SaveSprite("ReactorCore.png", MakeReactorCore(192, 192), 256f, false, true);
            SaveSprite("BuildingRuins.png", MakeRuins(384, 384), 256f, false, true);
            SaveSprite("DamageCracks.png", MakeDamageCracks(256, 256), 256f, false, true);
            SaveSprite("AetherBolt.png", MakeAetherBolt(128, 64), 128f, false, true);

            // UI frames (crisp Bilinear, no mipmaps)
            SaveSprite("UI_BrassPanel.png", MakeBrassPanel(256, 256, SlateDark, BrassGold, BrassDark), 128f, true, false, 32);
            SaveSprite("UI_BrassButton.png", MakeBrassPanel(256, 128, SlateMid, BrassGold, BrassDark), 128f, true, false, 32);
            SaveSprite("UI_BrassButton_Primary.png", MakeBrassPanel(256, 128, Hex("#0C5473"), BrassGold, BrassDark), 128f, true, false, 32);
            SaveSprite("UI_CardFrame.png", MakeBrassPanel(256, 320, new Color(0.15f, 0.17f, 0.27f, 0.98f), BrassGold, CopperDark), 128f, true, false, 32);

            GenerateUnitAndSpellSprites();
            AssetDatabase.Refresh();
        }

        public static void GenerateUnitAndSpellSprites()
        {
            Directory.CreateDirectory(OutputDir);

            // Units (256x256 / 320x320, SDF anti-aliased + bevel lit + mipmapped)
            SaveSprite("Unit_Warrior.png", MakeWarrior(256, 256), 256f, false, true);
            SaveSprite("Unit_Archer.png", MakeArcher(256, 256), 256f, false, true);
            SaveSprite("Unit_Golem.png", MakeGolem(320, 320), 256f, false, true);
            SaveSprite("Unit_Drone.png", MakeDroneBody(256, 256), 256f, false, true);
            SaveSprite("DroneRotor.png", MakeDroneRotor(128, 128), 256f, false, true);

            // Spell & Card Icons (256x256 crisp UI icons)
            SaveSprite("Icon_Fireball.png", MakeFireballIcon(256, 256), 256f, false, false);
            SaveSprite("Icon_Heal.png", MakeHealIcon(256, 256), 256f, false, false);

            // VFX, Shadows & Overlays
            SaveSprite("UnitShadow.png", MakeSoftEllipse(128, 64, new Color(0.03f, 0.04f, 0.08f, 0.58f)), 128f, false, true);
            SaveSprite("TeamRing.png", MakeTeamRing(256, 256), 256f, false, true);
            SaveSprite("UI_CostBadge.png", MakeCostBadge(128, 128), 128f, false, false);
            SaveSprite("UI_CardSelectGlow.png", MakeSelectGlow(256, 320), 128f, true, false, 28);
            SaveSprite("SpellAreaRing.png", MakeSpellRing(256, 256), 256f, false, true);
            SaveSprite("SpellAreaFill.png", MakeSpellFill(256, 256), 256f, false, true);
            SaveSprite("SoftSpark.png", MakeReactorCore(64, 64), 64f, false, true);
            SaveSprite("HealCrossParticle.png", MakeHealCrossParticle(64, 64), 64f, false, true);

            AssetDatabase.Refresh();
        }

        public static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{OutputDir}/{fileName}");
        }

        private static void SaveSprite(
            string fileName,
            Texture2D tex,
            float ppu,
            bool nineSlice,
            bool useMipmaps,
            int sliceBorder = 16)
        {
            string fullPath = Path.Combine(OutputDir, fileName);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(fullPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(fullPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.mipmapEnabled = useMipmaps;
                importer.filterMode = useMipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
                importer.anisoLevel = useMipmaps ? 4 : 1;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);

                if (nineSlice)
                {
                    importer.spriteBorder = new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder);
                }

                importer.SaveAndReimport();
            }
        }

        // ==================== ENVIRONMENT ====================

        private static Texture2D MakeSolid(int w, int h, Color c)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = c;
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeSkyBackdrop(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / h;
                Color baseCol = Color.Lerp(Hex("#141726"), Hex("#272B42"), ny);
                for (int x = 0; x < w; x++)
                {
                    Color c = baseCol;
                    // Subtle astronomical clockwork grid lines
                    float gx = Mathf.Abs((x % 64) - 0.5f);
                    float gy = Mathf.Abs((y % 64) - 0.5f);
                    if (gx < 1.2f || gy < 1.2f)
                    {
                        c = Color.Lerp(c, BrassGold, 0.055f);
                    }
                    // Soft stylized clouds
                    float n = ValueNoise(x * 0.014f, y * 0.014f) * 0.65f + ValueNoise(x * 0.032f + 17f, y * 0.028f) * 0.35f;
                    if (n > 0.55f)
                    {
                        c = Color.Lerp(c, SlateLight, (n - 0.55f) * 0.38f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeStoneFloor(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            int tile = 128;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int lx = x % tile;
                    int ly = y % tile;
                    int tx = x / tile;
                    int ty = y / tile;

                    float checker = ((tx + ty) % 2 == 0) ? 0.025f : -0.022f;
                    float grain = (ValueNoise(x * 0.09f, y * 0.09f) - 0.5f) * 0.055f;
                    Color c = OffsetColor(SlateMid, checker + grain);

                    // Top-left bevel highlight, bottom-right recessed shadow
                    if (lx < 4 || ly < 4)
                    {
                        c = Color.Lerp(c, SlateDeep, 0.62f);
                    }
                    else if (lx < 8 || ly >= tile - 6)
                    {
                        c = Color.Lerp(c, SlateLight, 0.20f);
                    }
                    else if (lx >= tile - 6 || ly < 8)
                    {
                        c = Color.Lerp(c, SlateDark, 0.30f);
                    }

                    // Recessed decorative inner brass groove
                    bool innerLine = (lx == 14 || lx == tile - 15) && (ly >= 14 && ly <= tile - 15)
                                  || (ly == 14 || ly == tile - 15) && (lx >= 14 && lx <= tile - 15);
                    if (innerLine)
                    {
                        c = Color.Lerp(c, SlateDark, 0.25f);
                    }

                    // Anti-aliased brass corner rivets
                    float rDist = Mathf.Min(
                        Mathf.Min(Vector2.Distance(new Vector2(lx, ly), new Vector2(14, 14)),
                                  Vector2.Distance(new Vector2(lx, ly), new Vector2(tile - 15, 14))),
                        Mathf.Min(Vector2.Distance(new Vector2(lx, ly), new Vector2(14, tile - 15)),
                                  Vector2.Distance(new Vector2(lx, ly), new Vector2(tile - 15, tile - 15))));
                    if (rDist < 4.5f)
                    {
                        float alpha = SmoothEdge(4.2f, rDist, 1.0f);
                        Color rivetCol = rDist < 2.2f ? BrassHighlight : BrassGold;
                        c = Color.Lerp(c, rivetCol, alpha * 0.72f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeCopperLane(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    float grain = (ValueNoise(x * 0.08f, y * 0.08f) - 0.5f) * 0.05f;
                    // Cylindrical metallic shading across road width
                    float sheen = Mathf.Sin(nx * Mathf.PI) * 0.09f;
                    Color c = OffsetColor(Color.Lerp(CopperDark, CopperRoad, 0.65f), grain + sheen);

                    // Metal cross-sleepers with highlight & shadow
                    int sy = y % 64;
                    if (sy < 6)
                    {
                        c = Color.Lerp(c, SlateDeep, 0.55f);
                    }
                    else if (sy < 10)
                    {
                        c = Color.Lerp(c, CopperLight, 0.22f);
                    }

                    // Twin outer brushed-brass guide rails
                    if (nx < 0.05f || nx > 0.95f)
                    {
                        c = SlateDeep;
                    }
                    else if (nx < 0.10f || nx > 0.90f)
                    {
                        c = BrassDark;
                    }
                    else if (nx < 0.16f || nx > 0.84f)
                    {
                        float railSheen = (nx < 0.13f || nx > 0.87f) ? 0.65f : 0.25f;
                        c = Color.Lerp(BrassGold, BrassHighlight, railSheen);
                    }
                    else if (nx < 0.185f || nx > 0.815f)
                    {
                        c = Color.Lerp(c, SlateDeep, 0.45f);
                    }
                    // Center dashed brass conduit
                    else if (Mathf.Abs(nx - 0.5f) < 0.028f && (y % 48 < 26))
                    {
                        c = Color.Lerp(BrassGold, BrassHighlight, 0.35f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeAetherChasm(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / h;
                float edgeDist = Mathf.Min(ny, 1f - ny);
                for (int x = 0; x < w; x++)
                {
                    Color c = Hex("#0B0F1A");
                    float swirl = ValueNoise(x * 0.025f, y * 0.03f) * 0.6f
                                + (Mathf.Sin(x * 0.035f + Mathf.Sin(y * 0.05f) * 2.5f) * 0.5f + 0.5f) * 0.4f;
                    Color mist = Color.Lerp(PlayerAether, PlayerAetherGlow, swirl * 0.55f);
                    float glowMask = Mathf.Clamp01(edgeDist * 3.8f);
                    c = Color.Lerp(c, mist, Mathf.Pow(swirl, 1.5f) * 0.36f * glowMask);

                    // Heavy beveled brass parapet edges
                    if (y < 10 || y >= h - 10)
                    {
                        c = BrassDark;
                    }
                    else if (y < 18 || y >= h - 18)
                    {
                        c = Color.Lerp(BrassGold, BrassHighlight, (y < 14 || y >= h - 14) ? 0.5f : 0.1f);
                    }
                    else if (y < 23 || y >= h - 23)
                    {
                        c = SlateDeep;
                    }

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeBrassBridge(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    float grain = (ValueNoise(x * 0.07f, y * 0.07f) - 0.5f) * 0.05f;
                    Color c = OffsetColor(CopperRoad, grain);

                    int plank = y % 36;
                    if (plank < 4) c = Color.Lerp(c, SlateDeep, 0.58f);
                    else if (plank < 8) c = Color.Lerp(c, CopperLight, 0.25f);

                    // Heavy brass bridge railings with glowing aether lanterns
                    if (nx < 0.05f || nx > 0.95f)
                    {
                        c = SlateDeep;
                    }
                    else if (nx < 0.14f || nx > 0.86f)
                    {
                        c = Color.Lerp(BrassDark, BrassGold, 0.7f);
                        if (nx > 0.07f && nx < 0.11f || nx > 0.89f && nx < 0.93f)
                        {
                            c = Color.Lerp(c, BrassHighlight, 0.45f);
                        }
                        int ly = y % 64;
                        if (ly > 22 && ly < 42 && (nx > 0.06f && nx < 0.13f || nx > 0.87f && nx < 0.94f))
                        {
                            float ldist = Mathf.Abs(ly - 32f) / 10f;
                            c = Color.Lerp(Color.white, PlayerAetherGlow, ldist);
                        }
                    }

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeSpawnZoneFrame(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    bool dash = ((x + y) / 16) % 2 == 0;
                    if (edge < 5 && dash)
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.85f));
                    }
                    else if (edge < 10)
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.16f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.08f));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // ==================== BUILDINGS ====================

        private static Texture2D MakeGearRingSprite(int w, int h, int teeth, float outerRFrac, float rootRFrac, float holeRFrac)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            float outerR = w * outerRFrac;
            float rootR = w * rootRFrac;
            float holeR = w * holeRFrac;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    float dist = p.magnitude;
                    float angle = Mathf.Atan2(p.y, p.x);

                    // Smooth trapezoidal gear teeth profile
                    float toothWave = Mathf.Clamp01((Mathf.Sin(angle * teeth) + 0.18f) * 3.0f);
                    float localOuter = Mathf.Lerp(rootR, outerR, toothWave);

                    float outerAlpha = SmoothEdge(localOuter, dist, 1.8f);
                    float innerAlpha = SmoothEdge(dist, holeR, 1.8f);
                    float alpha = outerAlpha * innerAlpha;

                    if (alpha > 0.005f)
                    {
                        float light = ComputeMetallicLight(p, outerR);
                        Color baseCol = dist > rootR - 4f ? BrassDark : BrassGold;
                        Color shaded = Color.Lerp(BrassDark, BrassHighlight, Mathf.Clamp01(0.35f + light * 0.55f));
                        shaded = Color.Lerp(baseCol, shaded, 0.65f);
                        // Dark rim outline for readability
                        if (localOuter - dist < 2.5f) shaded = Color.Lerp(shaded, SlateDeep, 0.5f);
                        tex.SetPixel(x, y, new Color(shaded.r, shaded.g, shaded.b, alpha));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeMainFortress(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);

            // Soft ambient drop shadow
            BlendCircleAA(tex, c + new Vector2(6, -8), w * 0.41f, new Color(0.03f, 0.04f, 0.08f, 0.45f), 14f);

            // Heavy octagonal/round stone bastion base
            BlendLitCircle(tex, c, w * 0.37f, SlateDark, SlateMid, 2f);
            BlendRingAA(tex, c, w * 0.37f, 10f, BrassGold, BrassHighlight, BrassDark);

            // Beveled square armored keep
            BlendLitRect(tex, c, w * 0.54f, h * 0.54f, 20f, SlateMid, SlateDark);
            BlendRectFrameAA(tex, c, w * 0.54f, h * 0.54f, 10f, BrassGold, BrassHighlight, BrassDark);

            // 4 corner brass steam chimneys / bastion towers
            float off = w * 0.26f;
            Vector2[] corners =
            {
                c + new Vector2(-off, -off), c + new Vector2(off, -off),
                c + new Vector2(-off, off), c + new Vector2(off, off)
            };
            foreach (Vector2 cp in corners)
            {
                BlendCircleAA(tex, cp + new Vector2(3, -4), w * 0.095f, new Color(0f, 0f, 0f, 0.35f), 4f);
                BlendLitCircle(tex, cp, w * 0.088f, BrassDark, BrassHighlight, 1.5f);
                BlendLitCircle(tex, cp, w * 0.062f, SlateDeep, SlateMid, 1.5f);
                BlendLitCircle(tex, cp, w * 0.032f, CopperDark, CopperLight, 1.2f);
            }

            // Inner reactor socket ring
            BlendLitCircle(tex, c, w * 0.21f, BrassDark, BrassHighlight, 1.8f);
            BlendLitCircle(tex, c, w * 0.165f, SlateDeep, SlateDark, 1.5f);

            tex.Apply();
            return tex;
        }

        private static Texture2D MakeDefenseTower(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);

            BlendCircleAA(tex, c + new Vector2(5, -6), w * 0.40f, new Color(0.03f, 0.04f, 0.08f, 0.42f), 12f);
            BlendLitCircle(tex, c, w * 0.36f, SlateDark, SlateMid, 2f);
            BlendRingAA(tex, c, w * 0.36f, 10f, BrassGold, BrassHighlight, BrassDark);

            // Copper induction ring with 4 cardinal rivets
            BlendLitCircle(tex, c, w * 0.255f, CopperDark, CopperLight, 1.8f);
            BlendLitCircle(tex, c, w * 0.19f, SlateDeep, SlateDark, 1.5f);

            float rOff = w * 0.305f;
            for (int i = 0; i < 4; i++)
            {
                float ang = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Vector2 rp = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rOff;
                BlendLitCircle(tex, rp, 8f, BrassDark, BrassHighlight, 1.2f);
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D MakeTurretCoil(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.44f);

            // Turret barrel pointing +Y
            BlendLitRect(tex, new Vector2(c.x, c.y + h * 0.22f), w * 0.19f, h * 0.42f, 6f, BrassGold, BrassDark);
            BlendLitRect(tex, new Vector2(c.x, c.y + h * 0.24f), w * 0.09f, h * 0.36f, 3f, CopperLight, CopperDark);

            // Two Tesla induction rings along barrel
            BlendLitRect(tex, new Vector2(c.x, c.y + h * 0.20f), w * 0.30f, h * 0.065f, 4f, BrassHighlight, BrassDark);
            BlendLitRect(tex, new Vector2(c.x, c.y + h * 0.33f), w * 0.26f, h * 0.060f, 4f, BrassHighlight, BrassDark);

            // Glowing emitter tip
            BlendCircleAA(tex, new Vector2(c.x, c.y + h * 0.44f), w * 0.08f, PlayerAetherGlow, 3f);

            // Turret mount hub
            BlendLitCircle(tex, c, w * 0.22f, BrassDark, BrassHighlight, 1.6f);
            BlendLitCircle(tex, c, w * 0.14f, SlateDeep, SlateMid, 1.5f);

            tex.Apply();
            return tex;
        }

        private static Texture2D MakeReactorCore(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            float maxR = w * 0.48f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c) / maxR;
                    if (d <= 1f)
                    {
                        float alpha = Mathf.Pow(1f - d, 1.45f);
                        float hot = d < 0.38f ? 1f : Mathf.Lerp(1f, 0.85f, (d - 0.38f) / 0.62f);
                        tex.SetPixel(x, y, new Color(hot, hot, hot, Mathf.Clamp01(alpha * 1.35f)));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeRuins(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);

            // Scorched blast crater
            BlendCircleAA(tex, c, w * 0.40f, new Color(0.08f, 0.08f, 0.11f, 0.88f), 18f);
            BlendCircleAA(tex, c, w * 0.31f, new Color(0.16f, 0.14f, 0.16f, 0.92f), 10f);

            // Shattered masonry & broken brass chunks
            BlendLitCircle(tex, c + new Vector2(-42, 26), 34f, SlateDeep, SlateMid, 2f);
            BlendLitCircle(tex, c + new Vector2(46, -22), 28f, CopperDark, CopperRoad, 2f);
            BlendLitCircle(tex, c + new Vector2(-18, -42), 24f, BrassDark, BrassGold, 2f);
            BlendLitCircle(tex, c + new Vector2(30, 38), 22f, SlateDeep, SlateLight, 2f);

            // Smoldering ember core
            BlendCircleAA(tex, c + new Vector2(8, 6), 28f, new Color(0.95f, 0.36f, 0.08f, 0.65f), 16f);
            BlendCircleAA(tex, c + new Vector2(8, 6), 11f, new Color(1f, 0.78f, 0.32f, 0.92f), 6f);

            tex.Apply();
            return tex;
        }

        private static Texture2D MakeDamageCracks(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            // Jagged dark fracture lines with subtle glowing ember seams
            DrawCrackLine(tex, c + new Vector2(-55, -45), c + new Vector2(-10, -8), 5f);
            DrawCrackLine(tex, c + new Vector2(-10, -8), c + new Vector2(48, 36), 4.5f);
            DrawCrackLine(tex, c + new Vector2(-10, -8), c + new Vector2(-32, 52), 4f);
            DrawCrackLine(tex, c + new Vector2(18, -50), c + new Vector2(42, -12), 3.5f);
            tex.Apply();
            return tex;
        }

        private static void DrawCrackLine(Texture2D tex, Vector2 a, Vector2 b, float width)
        {
            int steps = 90;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                Vector2 p = Vector2.Lerp(a, b, t);
                float jag = Mathf.Sin(t * Mathf.PI * 5f) * 5f;
                Vector2 perp = new Vector2(-(b.y - a.y), b.x - a.x).normalized;
                p += perp * jag;
                BlendCircleAA(tex, p, width, new Color(0.05f, 0.04f, 0.06f, 0.85f), 1.5f);
                BlendCircleAA(tex, p, width * 0.38f, new Color(1f, 0.45f, 0.12f, 0.65f), 1f);
            }
        }

        private static Texture2D MakeAetherBolt(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.58f, h * 0.5f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - c.x) / (w * 0.40f);
                    float dy = (y - c.y) / (h * 0.32f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= 1f)
                    {
                        float a = Mathf.Pow(1f - d, 1.25f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a * 1.3f)));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // ==================== 4 STEAMPUNK UNITS & SPELLS ====================

        private static Texture2D MakeWarrior(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);

            // Armored pauldrons & torso
            BlendLitCircle(tex, c, w * 0.27f, SlateDark, SlateMid, 2f);
            BlendRingAA(tex, c, w * 0.27f, 7f, BrassGold, BrassHighlight, BrassDark);

            // Round riveted brass shield (left)
            Vector2 sh = c + new Vector2(-46, -6);
            BlendCircleAA(tex, sh + new Vector2(3, -4), 40f, new Color(0f, 0f, 0f, 0.35f), 5f);
            BlendLitCircle(tex, sh, 38f, BrassDark, BrassHighlight, 1.8f);
            BlendLitCircle(tex, sh, 27f, CopperDark, CopperRoad, 1.6f);
            BlendLitCircle(tex, sh, 10f, BrassDark, BrassHighlight, 1.4f);

            // Gleaming steampunk halberd (right)
            BlendLitRect(tex, new Vector2(c.x + 42, c.y + 8), 11f, 128f, 3f, CopperLight, CopperDark);
            BlendLitRect(tex, new Vector2(c.x + 46, c.y + 62), 30f, 44f, 6f, Hex("#E8F1F8"), Hex("#8FA3B8"));
            BlendLitRect(tex, new Vector2(c.x + 42, c.y + 38), 22f, 10f, 3f, BrassHighlight, BrassDark);

            // Helmet with brass visor & crest
            BlendLitCircle(tex, c + new Vector2(0, 10), 34f, BrassDark, BrassHighlight, 1.8f);
            BlendLitCircle(tex, c + new Vector2(0, 10), 23f, SlateDeep, SlateMid, 1.6f);
            BlendLitRect(tex, new Vector2(c.x, c.y + 28), 11f, 28f, 4f, BrassHighlight, BrassDark);

            tex.Apply();
            return tex;
        }

        private static Texture2D MakeArcher(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.46f);

            // Hooded cloak shoulders
            BlendLitCircle(tex, c, w * 0.24f, SlateDeep, SlateMid, 2f);
            BlendRingAA(tex, c, w * 0.24f, 6f, CopperRoad, CopperLight, CopperDark);

            // Brass aether crossbow in front
            BlendLitRect(tex, new Vector2(c.x, c.y + 34), 112f, 12f, 5f, BrassHighlight, BrassDark);
            BlendLitRect(tex, new Vector2(c.x, c.y + 36), 16f, 64f, 4f, CopperLight, CopperDark);
            // Glowing aether bolt loaded in bow
            BlendCircleAA(tex, new Vector2(c.x, c.y + 64), 18f, new Color(PlayerAether.r, PlayerAether.g, PlayerAether.b, 0.55f), 8f);
            BlendCircleAA(tex, new Vector2(c.x, c.y + 64), 9f, Color.white, 3f);

            // Hood & twin brass aviator goggles
            BlendLitCircle(tex, c + new Vector2(0, 4), 28f, SlateDark, SlateLight, 1.8f);
            BlendLitCircle(tex, c + new Vector2(-11, 14), 10f, BrassDark, BrassHighlight, 1.2f);
            BlendLitCircle(tex, c + new Vector2(11, 14), 10f, BrassDark, BrassHighlight, 1.2f);
            BlendCircleAA(tex, c + new Vector2(-11, 14), 6f, PlayerAetherGlow, 1.2f);
            BlendCircleAA(tex, c + new Vector2(11, 14), 6f, PlayerAetherGlow, 1.2f);

            tex.Apply();
            return tex;
        }

        private static Texture2D MakeGolem(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);

            // Outer heavy gear shoulder frame
            Texture2D gear = MakeGearRingSprite(w, h, 8, 0.43f, 0.36f, 0.22f);
            AlphaBlit(tex, gear);
            Object.DestroyImmediate(gear);

            // Massive armored boiler torso
            BlendLitRect(tex, c, w * 0.62f, h * 0.56f, 22f, SlateMid, SlateDeep);
            BlendRectFrameAA(tex, c, w * 0.62f, h * 0.56f, 10f, BrassGold, BrassHighlight, BrassDark);

            // Twin heavy piston fists
            Vector2 lf = c + new Vector2(-92, 24);
            Vector2 rf = c + new Vector2(92, 24);
            BlendLitCircle(tex, lf, 38f, BrassDark, BrassHighlight, 2f);
            BlendLitCircle(tex, lf, 25f, CopperDark, CopperRoad, 1.6f);
            BlendLitCircle(tex, rf, 38f, BrassDark, BrassHighlight, 2f);
            BlendLitCircle(tex, rf, 25f, CopperDark, CopperRoad, 1.6f);

            // Glowing boiler furnace core in chest
            BlendLitCircle(tex, c, 46f, BrassDark, BrassHighlight, 2f);
            BlendCircleAA(tex, c, 34f, new Color(0.95f, 0.35f, 0.08f, 1f), 6f);
            BlendCircleAA(tex, c, 23f, new Color(1f, 0.65f, 0.18f, 1f), 6f);
            BlendCircleAA(tex, c, 12f, new Color(1f, 0.94f, 0.68f, 1f), 4f);

            tex.Apply();
            return tex;
        }

        private static Texture2D MakeDroneBody(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);

            // Twin swept brass wing struts
            BlendLitRect(tex, c, 168f, 18f, 7f, BrassHighlight, BrassDark);
            // Rotor housings left & right (spinning blades are separate DroneRotor children!)
            BlendRingAA(tex, c + new Vector2(-72, 0), 34f, 6f, BrassGold, BrassHighlight, BrassDark);
            BlendRingAA(tex, c + new Vector2(72, 0), 34f, 6f, BrassGold, BrassHighlight, BrassDark);

            // Central aerodynamic brass fuselage
            BlendLitCircle(tex, c, 42f, BrassDark, BrassHighlight, 1.8f);
            BlendLitCircle(tex, c, 30f, SlateDeep, SlateMid, 1.6f);
            // Glowing aether scanner lens
            BlendCircleAA(tex, c, 20f, PlayerAether, 4f);
            BlendCircleAA(tex, c + new Vector2(-4, 4), 10f, Color.white, 3f);

            tex.Apply();
            return tex;
        }

        private static Texture2D MakeDroneRotor(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            // Soft motion-blur disc + twin copper blades
            BlendCircleAA(tex, c, w * 0.44f, new Color(0.85f, 0.95f, 1f, 0.24f), 6f);
            BlendLitRect(tex, c, w * 0.86f, 12f, 5f, CopperLight, CopperDark);
            BlendLitRect(tex, c, 12f, h * 0.86f, 5f, CopperLight, CopperDark);
            BlendLitCircle(tex, c, 12f, BrassDark, BrassHighlight, 1.5f);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeFireballIcon(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            BlendCircleAA(tex, c, 94f, new Color(0.85f, 0.18f, 0.08f, 0.92f), 14f);
            BlendCircleAA(tex, c + new Vector2(-6, -6), 70f, new Color(1f, 0.48f, 0.10f, 1f), 10f);
            BlendCircleAA(tex, c + new Vector2(-10, -10), 40f, new Color(1f, 0.88f, 0.42f, 1f), 8f);
            BlendCircleAA(tex, c + new Vector2(-14, -14), 18f, Color.white, 5f);
            BlendRingAA(tex, c, 92f, 8f, BrassGold, BrassHighlight, BrassDark);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeHealIcon(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            BlendLitCircle(tex, c, 92f, Hex("#0E4A3E"), Hex("#1E8A72"), 2f);
            BlendRingAA(tex, c, 92f, 8f, BrassGold, BrassHighlight, BrassDark);
            Color mint = Hex("#72FFD2");
            BlendLitRect(tex, c, 36f, 114f, 8f, Color.white, mint);
            BlendLitRect(tex, c, 114f, 36f, 8f, Color.white, mint);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeHealCrossParticle(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            BlendLitRect(tex, c, 14f, 44f, 4f, Color.white, Hex("#80FFD8"));
            BlendLitRect(tex, c, 44f, 14f, 4f, Color.white, Hex("#80FFD8"));
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeSoftEllipse(int w, int h, Color col)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - c.x) / (w * 0.46f);
                    float dy = (y - c.y) / (h * 0.44f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= 1f)
                    {
                        tex.SetPixel(x, y, new Color(col.r, col.g, col.b, col.a * Mathf.Pow(1f - d * d, 1.3f)));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeTeamRing(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            float outer = w * 0.46f;
            float inner = outer - 14f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    float a = SmoothEdge(outer, d, 2f) * SmoothEdge(d, inner, 2f);
                    if (a > 0.005f)
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * 0.92f));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeCostBadge(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            BlendLitCircle(tex, c, w * 0.46f, BrassDark, BrassHighlight, 1.8f);
            BlendLitCircle(tex, c, w * 0.36f, Hex("#083B52"), Hex("#1476A1"), 1.6f);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeSelectGlow(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    if (edge < 14)
                    {
                        float a = 1f - edge / 14f;
                        tex.SetPixel(x, y, new Color(PlayerAetherGlow.r, PlayerAetherGlow.g, PlayerAetherGlow.b, a));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeSpellRing(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            float outer = w * 0.495f;
            float inner = outer - 10f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    float a = SmoothEdge(outer, d, 2f) * SmoothEdge(d, inner, 2f);
                    if (a > 0.005f)
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeSpellFill(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            float maxR = w * 0.49f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c) / maxR;
                    if (d <= 1f)
                    {
                        float a = Mathf.Lerp(0.85f, 0.22f, d) * SmoothEdge(1f, d, 0.03f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeBrassPanel(int w, int h, Color fill, Color borderLight, Color borderDark)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / h;
                Color gradFill = Color.Lerp(OffsetColor(fill, -0.03f), OffsetColor(fill, 0.04f), ny);
                for (int x = 0; x < w; x++)
                {
                    Color c = gradFill;
                    int edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    if (edge < 4)
                    {
                        c = SlateDeep;
                    }
                    else if (edge < 8)
                    {
                        c = borderDark;
                    }
                    else if (edge < 13)
                    {
                        c = Color.Lerp(borderLight, BrassHighlight, (edge == 10 || edge == 11) ? 0.55f : 0.1f);
                    }
                    else if (edge < 16)
                    {
                        c = borderDark;
                    }
                    else if (edge < 20)
                    {
                        c = Color.Lerp(c, SlateDeep, 0.35f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            // Anti-aliased brass corner rivets
            Vector2[] rivets =
            {
                new Vector2(22, 22), new Vector2(w - 23, 22),
                new Vector2(22, h - 23), new Vector2(w - 23, h - 23)
            };
            foreach (Vector2 r in rivets)
            {
                BlendLitCircle(tex, r, 5.5f, borderDark, BrassHighlight, 1.2f);
            }

            tex.Apply();
            return tex;
        }

        // ==================== AA / LIGHTING HELPERS ====================

        private static Texture2D ClearTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[w * h]);
            return tex;
        }

        private static float SmoothEdge(float edge, float value, float feather)
        {
            return Mathf.Clamp01((edge - value) / Mathf.Max(0.001f, feather) + 0.5f);
        }

        private static float ComputeMetallicLight(Vector2 relPos, float radius)
        {
            Vector2 n = relPos / Mathf.Max(1f, radius);
            Vector2 lightDir = new Vector2(-0.55f, 0.83f);
            return Mathf.Clamp01(Vector2.Dot(n, lightDir) * 0.5f + 0.5f);
        }

        private static void BlendPixel(Texture2D tex, int x, int y, Color src)
        {
            if (x < 0 || x >= tex.width || y < 0 || y >= tex.height || src.a <= 0.001f) return;
            Color dst = tex.GetPixel(x, y);
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return;
            Color outCol = (src * src.a + dst * dst.a * (1f - src.a)) / outA;
            outCol.a = outA;
            tex.SetPixel(x, y, outCol);
        }

        private static void BlendCircleAA(Texture2D tex, Vector2 c, float r, Color col, float feather)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - r - feather));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(c.x + r + feather));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - r - feather));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(c.y + r + feather));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    float a = SmoothEdge(r, d, feather) * col.a;
                    if (a > 0.003f)
                    {
                        BlendPixel(tex, x, y, new Color(col.r, col.g, col.b, a));
                    }
                }
            }
        }

        private static void BlendLitCircle(Texture2D tex, Vector2 c, float r, Color shadowCol, Color lightCol, float feather)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - r - feather));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(c.x + r + feather));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - r - feather));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(c.y + r + feather));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 rel = new Vector2(x, y) - c;
                    float d = rel.magnitude;
                    float a = SmoothEdge(r, d, feather);
                    if (a > 0.003f)
                    {
                        float l = ComputeMetallicLight(rel, r);
                        Color col = Color.Lerp(shadowCol, lightCol, l);
                        if (r - d < 2.2f) col = Color.Lerp(col, SlateDeep, 0.35f);
                        BlendPixel(tex, x, y, new Color(col.r, col.g, col.b, a));
                    }
                }
            }
        }

        private static void BlendRingAA(Texture2D tex, Vector2 c, float outerR, float thickness, Color midCol, Color hiCol, Color loCol)
        {
            float innerR = outerR - thickness;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - outerR - 3));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(c.x + outerR + 3));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - outerR - 3));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(c.y + outerR + 3));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 rel = new Vector2(x, y) - c;
                    float d = rel.magnitude;
                    float a = SmoothEdge(outerR, d, 1.6f) * SmoothEdge(d, innerR, 1.6f);
                    if (a > 0.003f)
                    {
                        float l = ComputeMetallicLight(rel, outerR);
                        Color col = l > 0.5f
                            ? Color.Lerp(midCol, hiCol, (l - 0.5f) * 2f)
                            : Color.Lerp(loCol, midCol, l * 2f);
                        BlendPixel(tex, x, y, new Color(col.r, col.g, col.b, a));
                    }
                }
            }
        }

        private static void BlendLitRect(Texture2D tex, Vector2 center, float w, float h, float cornerR, Color topCol, Color botCol)
        {
            Vector2 half = new Vector2(w * 0.5f, h * 0.5f);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(center.x - half.x - 3));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(center.x + half.x + 3));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(center.y - half.y - 3));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(center.y + half.y + 3));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float sdf = RoundedBoxSDF(p, half, cornerR);
                    float a = SmoothEdge(0f, sdf, 1.6f);
                    if (a > 0.003f)
                    {
                        float t = Mathf.Clamp01((p.y + half.y) / Mathf.Max(1f, h));
                        Color col = Color.Lerp(botCol, topCol, t);
                        if (sdf > -2.5f) col = Color.Lerp(col, SlateDeep, 0.3f);
                        BlendPixel(tex, x, y, new Color(col.r, col.g, col.b, a));
                    }
                }
            }
        }

        private static void BlendRectFrameAA(Texture2D tex, Vector2 center, float w, float h, float thickness, Color mid, Color hi, Color lo)
        {
            Vector2 half = new Vector2(w * 0.5f, h * 0.5f);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(center.x - half.x - 3));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(center.x + half.x + 3));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(center.y - half.y - 3));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(center.y + half.y + 3));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float outerSdf = RoundedBoxSDF(p, half, 18f);
                    float innerSdf = RoundedBoxSDF(p, half - Vector2.one * thickness, 12f);
                    float a = SmoothEdge(0f, outerSdf, 1.6f) * SmoothEdge(innerSdf, 0f, 1.6f);
                    if (a > 0.003f)
                    {
                        float l = ComputeMetallicLight(p, half.magnitude);
                        Color col = l > 0.5f ? Color.Lerp(mid, hi, (l - 0.5f) * 2f) : Color.Lerp(lo, mid, l * 2f);
                        BlendPixel(tex, x, y, new Color(col.r, col.g, col.b, a));
                    }
                }
            }
        }

        private static float RoundedBoxSDF(Vector2 p, Vector2 halfSize, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (halfSize - Vector2.one * radius);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude
                 + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        private static void AlphaBlit(Texture2D dst, Texture2D src)
        {
            for (int y = 0; y < Mathf.Min(dst.height, src.height); y++)
            {
                for (int x = 0; x < Mathf.Min(dst.width, src.width); x++)
                {
                    BlendPixel(dst, x, y, src.GetPixel(x, y));
                }
            }
        }

        private static float ValueNoise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(ix, iy);
            float b = Hash(ix + 1, iy);
            float c = Hash(ix, iy + 1);
            float d = Hash(ix + 1, iy + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float Hash(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7fffffff) / (float)0x7fffffff;
        }

        private static Color OffsetColor(Color c, float delta)
        {
            return new Color(
                Mathf.Clamp01(c.r + delta),
                Mathf.Clamp01(c.g + delta),
                Mathf.Clamp01(c.b + delta),
                c.a);
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
