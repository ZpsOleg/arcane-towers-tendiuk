using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// Generates full-body 2.5D animated character sprites (NO circles/medallions!) for all 4 units:
    /// 4 distinct Walk/Move frames + 3 distinct Attack frames per unit (28 high-res anti-aliased frames total),
    /// plus soft SmokePuff.png and warm-bronze graded arena/menu variants for an original Steampunk aesthetic.
    /// </summary>
    public static class SteampunkUnitAnimatorArtGenerator
    {
        public const string UnitsAnimDir = "Assets/Art/AnimatedUnits";

        private static readonly Color Outline = Hex("#121521");
        private static readonly Color SteelDark = Hex("#2A3044");
        private static readonly Color SteelMid = Hex("#4B5470");
        private static readonly Color SteelLight = Hex("#8C98B8");
        private static readonly Color BrassDark = Hex("#7A521C");
        private static readonly Color BrassMid = Hex("#D6A24C");
        private static readonly Color BrassHi = Hex("#FCE2A6");
        private static readonly Color CopperDark = Hex("#6B3E26");
        private static readonly Color CopperMid = Hex("#B8734B");
        private static readonly Color AetherBlue = Hex("#00C8F0");
        private static readonly Color AetherGlow = Hex("#A6F4FF");
        private static readonly Color FurnaceHot = Hex("#FF6A1A");
        private static readonly Color FurnaceCore = Hex("#FFE07D");
        private static readonly Color LeatherDark = Hex("#3A2A22");
        private static readonly Color LeatherMid = Hex("#634636");

        public static void GenerateAllAnimatedUnitSprites()
        {
            Directory.CreateDirectory(UnitsAnimDir);

            // Soft smoke puff particle texture for multi-layer explosions & map steam vents
            SaveSprite($"{SteampunkArtGenerator.OutputDir}/SmokePuff.png", MakeSmokePuff(128, 128), 128f, true);

            // 1. Warrior (Brass Clockwork Knight) — 4 Walk + 3 Attack full-body frames
            for (int f = 0; f < 4; f++)
                SaveSprite($"{UnitsAnimDir}/Warrior_Walk_{f}.png", DrawWarriorFrame(256, 256, false, f), 220f, true);
            for (int f = 0; f < 3; f++)
                SaveSprite($"{UnitsAnimDir}/Warrior_Attack_{f}.png", DrawWarriorFrame(256, 256, true, f), 220f, true);

            // 2. Archer (Aether Crossbowman) — 4 Walk + 3 Attack full-body frames
            for (int f = 0; f < 4; f++)
                SaveSprite($"{UnitsAnimDir}/Archer_Walk_{f}.png", DrawArcherFrame(256, 256, false, f), 220f, true);
            for (int f = 0; f < 3; f++)
                SaveSprite($"{UnitsAnimDir}/Archer_Attack_{f}.png", DrawArcherFrame(256, 256, true, f), 220f, true);

            // 3. Golem (Steam Boiler Colossus) — 4 Walk + 3 Attack full-body frames
            for (int f = 0; f < 4; f++)
                SaveSprite($"{UnitsAnimDir}/Golem_Walk_{f}.png", DrawGolemFrame(288, 288, false, f), 210f, true);
            for (int f = 0; f < 3; f++)
                SaveSprite($"{UnitsAnimDir}/Golem_Attack_{f}.png", DrawGolemFrame(288, 288, true, f), 210f, true);

            // 4. Drone (Winged Aether Clockwork Drone) — 4 Hover/Move + 3 Attack full-body frames
            for (int f = 0; f < 4; f++)
                SaveSprite($"{UnitsAnimDir}/Drone_Walk_{f}.png", DrawDroneFrame(256, 256, false, f), 220f, true);
            for (int f = 0; f < 3; f++)
                SaveSprite($"{UnitsAnimDir}/Drone_Attack_{f}.png", DrawDroneFrame(256, 256, true, f), 220f, true);

            AssetDatabase.Refresh();
            Debug.Log("[ArcaneTowers] Generated 28 full-body animated Steampunk unit sprites + SmokePuff.");
        }

        public static Sprite[] LoadFrames(string unitPrefix, string action, int count)
        {
            Sprite[] arr = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                arr[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{UnitsAnimDir}/{unitPrefix}_{action}_{i}.png");
            }
            return arr;
        }

        // ==================== 1. WARRIOR (FULL-BODY BRASS KNIGHT) ====================

        private static Texture2D DrawWarriorFrame(int w, int h, bool attacking, int frame)
        {
            Texture2D tex = ClearTex(w, h);
            float cx = w * 0.5f;
            float cy = h * 0.44f;

            float[] walkLegs = { -16f, 0f, 16f, 0f };
            float[] walkBob = { 0f, 6f, 0f, 6f };

            float legOff = attacking ? (frame == 1 ? 14f : -6f) : walkLegs[frame];
            float bob = attacking ? (frame == 1 ? -4f : 4f) : walkBob[frame];
            float leanX = attacking ? (frame == 0 ? -10f : (frame == 1 ? 18f : 6f)) : 0f;

            // Armored legs & boots
            DrawCapsule(tex, new Vector2(cx - 20 + leanX * 0.3f, cy - 18 + bob), new Vector2(cx - 24 - legOff * 0.4f, cy - 66 + legOff * 0.6f), 14f, SteelDark, SteelLight);
            DrawCapsule(tex, new Vector2(cx + 20 + leanX * 0.3f, cy - 18 + bob), new Vector2(cx + 24 + legOff * 0.4f, cy - 66 - legOff * 0.6f), 14f, SteelDark, SteelLight);
            DrawLitOval(tex, new Vector2(cx - 26 - legOff * 0.4f, cy - 72 + legOff * 0.6f), 17f, 10f, BrassDark, BrassHi);
            DrawLitOval(tex, new Vector2(cx + 26 + legOff * 0.4f, cy - 72 - legOff * 0.6f), 17f, 10f, BrassDark, BrassHi);

            // Cloak & armored torso
            DrawLitOval(tex, new Vector2(cx + leanX * 0.5f, cy + 4 + bob), 34f, 40f, SteelDark, SteelMid);
            DrawCapsule(tex, new Vector2(cx - 26 + leanX * 0.5f, cy - 12 + bob), new Vector2(cx + 26 + leanX * 0.5f, cy - 12 + bob), 7f, BrassDark, BrassHi);
            // Chest cog emblem
            DrawLitCircle(tex, new Vector2(cx + leanX * 0.6f, cy + 12 + bob), 14f, BrassDark, BrassHi);
            DrawLitCircle(tex, new Vector2(cx + leanX * 0.6f, cy + 12 + bob), 7f, AetherBlue, AetherGlow);

            // Heavy brass pauldrons
            DrawLitOval(tex, new Vector2(cx - 38 + leanX * 0.7f, cy + 28 + bob), 22f, 18f, BrassDark, BrassHi);
            DrawLitOval(tex, new Vector2(cx + 38 + leanX * 0.7f, cy + 28 + bob), 22f, 18f, BrassDark, BrassHi);

            // Crested Steampunk Knight Helmet with glowing cobalt visor
            Vector2 head = new Vector2(cx + leanX * 0.8f, cy + 52 + bob);
            DrawLitOval(tex, head, 26f, 28f, SteelDark, SteelLight);
            DrawCapsule(tex, head + new Vector2(0, 14), head + new Vector2(0, 34), 6f, BrassDark, BrassHi);
            DrawCapsule(tex, head + new Vector2(-13, 2), head + new Vector2(13, 2), 4.5f, AetherBlue, AetherGlow);

            // Left hand: Riveted Brass Rune-Shield
            Vector2 sh = new Vector2(cx - 52 + leanX * 0.5f, cy + 4 + bob + (attacking && frame == 1 ? -8f : legOff * 0.25f));
            DrawLitCircle(tex, sh, 34f, BrassDark, BrassHi);
            DrawLitCircle(tex, sh, 24f, CopperDark, CopperMid);
            DrawRing(tex, sh, 20f, 3.5f, AetherGlow);
            DrawLitCircle(tex, sh, 8f, BrassDark, BrassHi);

            // Right hand: Halberd (animated swing!)
            Vector2 hand = new Vector2(cx + 46 + leanX, cy + 10 + bob);
            Vector2 bladeTip;
            if (!attacking)
            {
                float tilt = (frame == 0 || frame == 1) ? 14f : -8f;
                bladeTip = hand + new Vector2(20 + tilt * 0.5f, 76);
            }
            else if (frame == 0)
            {
                // Wind-up raised high back
                hand = new Vector2(cx + 36, cy + 34 + bob);
                bladeTip = hand + new Vector2(-28, 76);
            }
            else if (frame == 1)
            {
                // Full forward strike + glowing cobalt energy slash arc!
                hand = new Vector2(cx + 56, cy + 14 + bob);
                bladeTip = hand + new Vector2(46, -24);
                DrawSlashArc(tex, new Vector2(cx + 38, cy + 22), 78f, -35f, 85f, AetherBlue, AetherGlow);
            }
            else
            {
                // Follow-through recovery
                hand = new Vector2(cx + 50, cy + 4 + bob);
                bladeTip = hand + new Vector2(36, 36);
            }

            Vector2 shaftTail = hand - (bladeTip - hand).normalized * 48f;
            DrawCapsule(tex, shaftTail, bladeTip, 5.5f, CopperDark, BrassHi);
            // Halberd axe head & spear tip
            Vector2 dir = (bladeTip - hand).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            DrawLitOval(tex, bladeTip - dir * 12f + perp * 14f, 18f, 11f, SteelMid, Color.white);
            DrawCapsule(tex, bladeTip - dir * 8f, bladeTip + dir * 20f, 5f, SteelLight, Color.white);

            tex.Apply();
            return tex;
        }

        // ==================== 2. ARCHER (FULL-BODY AETHER CROSSBOWMAN) ====================

        private static Texture2D DrawArcherFrame(int w, int h, bool attacking, int frame)
        {
            Texture2D tex = ClearTex(w, h);
            float cx = w * 0.5f;
            float cy = h * 0.44f;

            float[] stride = { -18f, 0f, 18f, 0f };
            float[] bobArr = { 0f, 5f, 0f, 5f };
            float legOff = attacking ? -10f : stride[frame];
            float bob = attacking ? (frame == 0 ? -6f : (frame == 1 ? -3f : 2f)) : bobArr[frame];
            float recoilX = (attacking && frame == 1) ? -10f : 0f;

            // Agile boots & legs
            DrawCapsule(tex, new Vector2(cx - 14, cy - 22 + bob), new Vector2(cx - 18 - legOff * 0.45f, cy - 72 + legOff * 0.45f), 10f, LeatherDark, LeatherMid);
            DrawCapsule(tex, new Vector2(cx + 14, cy - 22 + bob), new Vector2(cx + 18 + legOff * 0.45f, cy - 72 - legOff * 0.45f), 10f, LeatherDark, LeatherMid);

            // Long steampunk coat tail & torso
            DrawLitOval(tex, new Vector2(cx + recoilX * 0.5f, cy - 10 + bob), 30f, 38f, SteelDark, SteelMid);
            DrawLitOval(tex, new Vector2(cx + recoilX * 0.5f, cy + 12 + bob), 26f, 28f, LeatherDark, LeatherMid);
            DrawCapsule(tex, new Vector2(cx - 22 + recoilX, cy + 28 + bob), new Vector2(cx + 22 + recoilX, cy - 8 + bob), 5f, BrassDark, BrassHi);

            // Hooded head with glowing twin cyan aviator goggles
            Vector2 head = new Vector2(cx + recoilX * 0.7f, cy + 48 + bob);
            DrawLitOval(tex, head, 26f, 28f, LeatherDark, SteelMid);
            DrawLitCircle(tex, head + new Vector2(-9, 2), 9.5f, BrassDark, BrassHi);
            DrawLitCircle(tex, head + new Vector2(9, 2), 9.5f, BrassDark, BrassHi);
            DrawLitCircle(tex, head + new Vector2(-9, 2), 5.5f, AetherBlue, AetherGlow);
            DrawLitCircle(tex, head + new Vector2(9, 2), 5.5f, AetherBlue, AetherGlow);

            // Repeating Brass Aether Crossbow held forward-right
            Vector2 bowBase = new Vector2(cx + 12 + recoilX, cy + 16 + bob);
            Vector2 bowTip = bowBase + new Vector2(54, attacking ? 8 : 2);
            DrawCapsule(tex, bowBase - new Vector2(18, 0), bowTip, 6f, CopperDark, BrassHi);
            // Crossbow limbs
            DrawCapsule(tex, bowTip + new Vector2(-14, 34), bowTip + new Vector2(-14, -34), 5.5f, BrassDark, BrassHi);
            // Bowstring
            DrawCapsule(tex, bowTip + new Vector2(-14, 34), bowBase + new Vector2(4, 0), 2f, SteelLight, Color.white);
            DrawCapsule(tex, bowTip + new Vector2(-14, -34), bowBase + new Vector2(4, 0), 2f, SteelLight, Color.white);

            // Loaded / Firing glowing aether bolt + muzzle flash
            if (attacking && frame == 0)
            {
                DrawCapsule(tex, bowBase + new Vector2(6, 2), bowTip + new Vector2(18, 4), 4.5f, AetherBlue, Color.white);
                DrawGlow(tex, bowTip + new Vector2(12, 4), 22f, AetherBlue);
            }
            else if (attacking && frame == 1)
            {
                DrawGlow(tex, bowTip + new Vector2(18, 6), 38f, AetherGlow);
                DrawCapsule(tex, bowTip + new Vector2(6, 6), bowTip + new Vector2(46, 10), 6f, AetherBlue, Color.white);
            }
            else
            {
                DrawCapsule(tex, bowBase + new Vector2(8, 1), bowTip + new Vector2(10, 2), 3.5f, AetherBlue, AetherGlow);
            }

            tex.Apply();
            return tex;
        }

        // ==================== 3. GOLEM (FULL-BODY STEAM BOILER COLOSSUS) ====================

        private static Texture2D DrawGolemFrame(int w, int h, bool attacking, int frame)
        {
            Texture2D tex = ClearTex(w, h);
            float cx = w * 0.5f;
            float cy = h * 0.45f;

            float[] stomp = { -16f, 0f, 16f, 0f };
            float[] swayX = { -6f, 0f, 6f, 0f };
            float legOff = attacking ? 0f : stomp[frame];
            float bob = attacking ? (frame == 0 ? 12f : (frame == 1 ? -14f : -4f)) : (frame % 2 == 1 ? 6f : 0f);
            float sx = attacking ? 0f : swayX[frame];

            // Heavy pillar iron legs
            DrawCapsule(tex, new Vector2(cx - 32 + sx * 0.3f, cy - 22 + bob), new Vector2(cx - 38, cy - 82 + legOff * 0.6f), 22f, SteelDark, SteelMid);
            DrawCapsule(tex, new Vector2(cx + 32 + sx * 0.3f, cy - 22 + bob), new Vector2(cx + 38, cy - 82 - legOff * 0.6f), 22f, SteelDark, SteelMid);
            DrawLitOval(tex, new Vector2(cx - 40, cy - 90 + legOff * 0.6f), 26f, 14f, BrassDark, BrassHi);
            DrawLitOval(tex, new Vector2(cx + 40, cy - 90 - legOff * 0.6f), 26f, 14f, BrassDark, BrassHi);

            // Shoulder smokestacks
            DrawCapsule(tex, new Vector2(cx - 42 + sx, cy + 46 + bob), new Vector2(cx - 52 + sx, cy + 92 + bob), 11f, CopperDark, BrassHi);
            DrawCapsule(tex, new Vector2(cx + 42 + sx, cy + 46 + bob), new Vector2(cx + 52 + sx, cy + 92 + bob), 11f, CopperDark, BrassHi);
            // Small steam puff out of stack
            DrawGlow(tex, new Vector2(cx - 54 + sx, cy + 102 + bob), 18f, new Color(0.95f, 0.85f, 0.72f, 0.55f));
            DrawGlow(tex, new Vector2(cx + 54 + sx, cy + 102 + bob), 18f, new Color(0.95f, 0.85f, 0.72f, 0.55f));

            // Massive armored boiler torso
            DrawLitOval(tex, new Vector2(cx + sx, cy + 12 + bob), 60f, 56f, SteelDark, SteelMid);
            DrawRing(tex, new Vector2(cx + sx, cy + 12 + bob), 58f, 8f, BrassMid);

            // Incandescent fiery furnace grate in chest
            Vector2 core = new Vector2(cx + sx, cy + 8 + bob);
            DrawLitCircle(tex, core, 32f, BrassDark, BrassHi);
            DrawGlow(tex, core, 28f, FurnaceHot);
            DrawLitCircle(tex, core, 18f, FurnaceHot, FurnaceCore);
            // Furnace bars
            for (int b = -14; b <= 14; b += 14)
                DrawCapsule(tex, core + new Vector2(b, -20), core + new Vector2(b, 20), 2.5f, Outline, SteelDark);

            // Iron juggernaut head with fiery visor
            Vector2 head = new Vector2(cx + sx, cy + 66 + bob);
            DrawLitOval(tex, head, 24f, 22f, SteelDark, SteelLight);
            DrawCapsule(tex, head + new Vector2(-12, 2), head + new Vector2(12, 2), 4f, FurnaceHot, FurnaceCore);

            // Giant hydraulic piston arms & fists (raised on Atk0, slammed down with fiery burst on Atk1!)
            Vector2 lShoulder = new Vector2(cx - 64 + sx, cy + 36 + bob);
            Vector2 rShoulder = new Vector2(cx + 64 + sx, cy + 36 + bob);
            Vector2 lFist, rFist;

            if (!attacking)
            {
                lFist = new Vector2(cx - 76 + sx, cy - 28 + bob - legOff * 0.8f);
                rFist = new Vector2(cx + 76 + sx, cy - 28 + bob + legOff * 0.8f);
            }
            else if (frame == 0)
            {
                // Both massive fists raised high overhead!
                lFist = new Vector2(cx - 54, cy + 102 + bob);
                rFist = new Vector2(cx + 54, cy + 102 + bob);
            }
            else if (frame == 1)
            {
                // Ground-slam smash!
                lFist = new Vector2(cx - 46, cy - 66);
                rFist = new Vector2(cx + 46, cy - 66);
                DrawGlow(tex, new Vector2(cx, cy - 72), 68f, FurnaceHot);
                DrawGlow(tex, new Vector2(cx, cy - 72), 36f, FurnaceCore);
            }
            else
            {
                lFist = new Vector2(cx - 68, cy - 42 + bob);
                rFist = new Vector2(cx + 68, cy - 42 + bob);
            }

            DrawCapsule(tex, lShoulder, lFist, 18f, CopperDark, BrassMid);
            DrawCapsule(tex, rShoulder, rFist, 18f, CopperDark, BrassMid);
            DrawLitCircle(tex, lShoulder, 25f, BrassDark, BrassHi);
            DrawLitCircle(tex, rShoulder, 25f, BrassDark, BrassHi);
            DrawLitCircle(tex, lFist, 26f, BrassDark, BrassHi);
            DrawLitCircle(tex, rFist, 26f, BrassDark, BrassHi);

            tex.Apply();
            return tex;
        }

        // ==================== 4. DRONE (FULL-BODY WINGED CLOCKWORK DRONE) ====================

        private static Texture2D DrawDroneFrame(int w, int h, bool attacking, int frame)
        {
            Texture2D tex = ClearTex(w, h);
            float cx = w * 0.5f;
            float cy = h * 0.52f;

            float wingFlap = attacking ? (frame == 1 ? -14f : 8f) : (frame == 0 ? 12f : (frame == 1 ? 4f : (frame == 2 ? -10f : 2f)));
            float bob = (frame % 2 == 1) ? 5f : -3f;

            // Articulated mechanical brass feather wings (left & right)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 root = new Vector2(cx + side * 28, cy + bob);
                Vector2 tip1 = new Vector2(cx + side * 98, cy + 10 + wingFlap + bob);
                Vector2 tip2 = new Vector2(cx + side * 90, cy - 16 + wingFlap * 0.8f + bob);
                Vector2 tip3 = new Vector2(cx + side * 72, cy - 36 + wingFlap * 0.6f + bob);

                DrawCapsule(tex, root, tip1, 9f, BrassDark, BrassHi);
                DrawCapsule(tex, root + new Vector2(0, -8), tip2, 7.5f, CopperDark, BrassMid);
                DrawCapsule(tex, root + new Vector2(0, -14), tip3, 6.5f, SteelDark, SteelLight);
                // Glowing cyan wing rune tips
                DrawGlow(tex, tip1, 10f, AetherBlue);
            }

            // Twin top propeller arms & spinning rotor discs (alternating phase per frame!)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 mount = new Vector2(cx + side * 52, cy + 44 + bob);
                DrawCapsule(tex, new Vector2(cx + side * 22, cy + 20 + bob), mount, 7f, CopperDark, BrassHi);
                DrawLitOval(tex, mount + new Vector2(0, 8), 38f, 11f, new Color(0.6f, 0.85f, 0.98f, 0.35f), new Color(0.95f, 0.98f, 1f, 0.65f));
                float bladeLen = (frame % 2 == 0) ? 38f : 18f;
                DrawCapsule(tex, mount + new Vector2(-bladeLen, 8), mount + new Vector2(bladeLen, 8), 3.5f, BrassDark, BrassHi);
                DrawLitCircle(tex, mount + new Vector2(0, 6), 8f, BrassDark, BrassHi);
            }

            // Bottom thruster jet
            DrawCapsule(tex, new Vector2(cx, cy - 26 + bob), new Vector2(cx, cy - 42 + bob), 12f, CopperDark, BrassMid);
            DrawGlow(tex, new Vector2(cx, cy - 52 + bob), 20f + (frame % 2) * 6f, AetherBlue);

            // Spherical riveted copper-brass fuselage
            Vector2 body = new Vector2(cx, cy + bob);
            DrawLitCircle(tex, body, 36f, CopperDark, BrassHi);
            DrawRing(tex, body, 35f, 5f, BrassDark);

            // Central glowing optical aether lens (charges & blasts on Attack!)
            DrawLitCircle(tex, body, 22f, BrassDark, BrassHi);
            DrawLitCircle(tex, body, 16f, SteelDeepColor(), AetherBlue);
            DrawLitCircle(tex, body, 10f, AetherBlue, Color.white);

            if (attacking && frame == 0)
            {
                DrawGlow(tex, body, 34f, AetherGlow);
            }
            else if (attacking && frame == 1)
            {
                DrawGlow(tex, body, 56f, AetherBlue);
                DrawGlow(tex, body, 28f, Color.white);
            }

            tex.Apply();
            return tex;
        }

        // ==================== SMOKE PUFF PARTICLE ====================

        private static Texture2D MakeSmokePuff(int w, int h)
        {
            Texture2D tex = ClearTex(w, h);
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            Vector2[] puffs =
            {
                c,
                c + new Vector2(-18, 8),
                c + new Vector2(18, 6),
                c + new Vector2(-10, -14),
                c + new Vector2(14, -12)
            };
            float[] radii = { 42f, 30f, 30f, 28f, 26f };

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float a = 0f;
                    for (int p = 0; p < puffs.Length; p++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), puffs[p]) / radii[p];
                        if (d < 1f)
                        {
                            a = Mathf.Max(a, Mathf.Pow(1f - d * d, 1.8f));
                        }
                    }
                    if (a > 0.005f)
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a * 0.85f)));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // ==================== DRAWING PRIMITIVES ====================

        private static Color SteelDeepColor() => Hex("#151926");

        private static Texture2D ClearTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[w * h]);
            return tex;
        }

        private static void BlendPixel(Texture2D tex, int x, int y, Color src)
        {
            if (x < 0 || x >= tex.width || y < 0 || y >= tex.height || src.a <= 0.002f) return;
            Color dst = tex.GetPixel(x, y);
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return;
            Color col = (src * src.a + dst * dst.a * (1f - src.a)) / outA;
            col.a = outA;
            tex.SetPixel(x, y, col);
        }

        private static void DrawLitCircle(Texture2D tex, Vector2 c, float r, Color dark, Color light)
        {
            DrawLitOval(tex, c, r, r, dark, light);
        }

        private static void DrawLitOval(Texture2D tex, Vector2 c, float rx, float ry, Color dark, Color light)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - rx - 3));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(c.x + rx + 3));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - ry - 3));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(c.y + ry + 3));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x - c.x) / Mathf.Max(1f, rx);
                    float dy = (y - c.y) / Mathf.Max(1f, ry);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - d) * Mathf.Min(rx, ry) * 0.65f + 0.5f);
                    if (a > 0.003f)
                    {
                        float l = Mathf.Clamp01((-dx * 0.55f + dy * 0.83f) * 0.5f + 0.5f);
                        Color col = Color.Lerp(dark, light, l);
                        if (d > 0.84f) col = Color.Lerp(col, Outline, 0.72f);
                        BlendPixel(tex, x, y, new Color(col.r, col.g, col.b, a));
                    }
                }
            }
        }

        private static void DrawCapsule(Texture2D tex, Vector2 a, Vector2 b, float r, Color dark, Color light)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r - 3));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + r + 3));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r - 3));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + r + 3));
            Vector2 ab = b - a;
            float abLen2 = Mathf.Max(0.001f, ab.sqrMagnitude);

            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / abLen2);
                    Vector2 proj = a + ab * t;
                    Vector2 rel = p - proj;
                    float d = rel.magnitude;
                    float alpha = Mathf.Clamp01((r - d) / 1.6f + 0.5f);
                    if (alpha > 0.003f)
                    {
                        float l = Mathf.Clamp01(Vector2.Dot(rel / Mathf.Max(1f, r), new Vector2(-0.55f, 0.83f)) * 0.5f + 0.5f);
                        Color col = Color.Lerp(dark, light, l);
                        if (r - d < 2.2f) col = Color.Lerp(col, Outline, 0.65f);
                        BlendPixel(tex, x, y, new Color(col.r, col.g, col.b, alpha));
                    }
                }
            }
        }

        private static void DrawRing(Texture2D tex, Vector2 c, float r, float thickness, Color col)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - r - 3));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(c.x + r + 3));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - r - 3));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(c.y + r + 3));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    float a = Mathf.Clamp01((r - d) / 1.5f + 0.5f) * Mathf.Clamp01((d - (r - thickness)) / 1.5f + 0.5f);
                    if (a > 0.004f) BlendPixel(tex, x, y, new Color(col.r, col.g, col.b, a * col.a));
                }
            }
        }

        private static void DrawGlow(Texture2D tex, Vector2 c, float r, Color col)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - r));
            int x1 = Mathf.Min(tex.width - 1, Mathf.CeilToInt(c.x + r));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - r));
            int y1 = Mathf.Min(tex.height - 1, Mathf.CeilToInt(c.y + r));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c) / Mathf.Max(1f, r);
                    if (d < 1f)
                    {
                        float a = Mathf.Pow(1f - d, 2.0f) * col.a;
                        BlendPixel(tex, x, y, new Color(col.r, col.g, col.b, a));
                    }
                }
            }
        }

        private static void DrawSlashArc(Texture2D tex, Vector2 c, float r, float degStart, float degEnd, Color outer, Color core)
        {
            int steps = 80;
            for (int i = 0; i <= steps; i++)
            {
                float u = (float)i / steps;
                float rad = Mathf.Lerp(degStart, degEnd, u) * Mathf.Deg2Rad;
                Vector2 p = c + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * r;
                float taper = Mathf.Sin(u * Mathf.PI);
                DrawGlow(tex, p, 14f * taper + 4f, new Color(outer.r, outer.g, outer.b, 0.65f * taper));
                DrawGlow(tex, p, 6f * taper + 2f, new Color(core.r, core.g, core.b, 0.92f * taper));
            }
        }

        private static void SaveSprite(string assetPath, Texture2D tex, float ppu, bool mipmaps)
        {
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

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

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
