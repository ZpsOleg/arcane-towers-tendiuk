using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// Synthesizes original, license-free 16-bit Stereo PCM .wav music and SFX
    /// tailored to the "Clockwork Aether" (Arcane Steampunk) theme:
    /// - ClockworkAether_Menu.wav: 32s lush orchestral steampunk overture (organ, strings, celesta, clockwork, stereo reverb)
    /// - ClockworkAether_Battle.wav: 32s driving battle march (brass lead, spiccato strings, timpani, anvil/snare, stereo reverb)
    /// - 13 rich gameplay SFX including FireballCharge (1.5s gear wind-up) and lush Victory/Defeat/Draw fanfares.
    /// </summary>
    public static class SteampunkAudioGenerator
    {
        public const string MusicDir = "Assets/Audio/Music";
        public const string SfxDir = "Assets/Audio/SFX";
        private const int SampleRate = 44100;

        public static void GenerateFinalMusicAndTeslaSfx()
        {
            Directory.CreateDirectory(MusicDir);
            Directory.CreateDirectory(SfxDir);

            // Regenerate ONLY Battle music (lead removed; Menu & Fanfares stay intact with fixed lead!)
            float[] battleStereo = SynthesizeBattleMarch(32.0f);
            WriteStereoWav(Path.Combine(MusicDir, "ClockworkAether_Battle.wav"), battleStereo);
            WriteStereoWav(Path.Combine(MusicDir, "ClockworkAether_Theme.wav"), battleStereo);

            // Generate new Tesla Pulse charge + discharge SFX
            WriteMonoWav(Path.Combine(SfxDir, "SFX_TeslaCharge.wav"), SynthesizeTeslaCharge(1.00f));
            WriteMonoWav(Path.Combine(SfxDir, "SFX_TeslaPulse.wav"), SynthesizeTeslaPulse(0.68f));

            AssetDatabase.Refresh();
            Debug.Log("[ArcaneTowers] Regenerated Battle music (no lead) and Tesla Pulse SFX.");
        }

        public static void GenerateMusicAndFanfaresOnly()
        {
            Directory.CreateDirectory(MusicDir);
            Directory.CreateDirectory(SfxDir);

            WriteStereoWav(Path.Combine(MusicDir, "ClockworkAether_Menu.wav"), SynthesizeMenuOverture(32.0f));

            float[] battleStereo = SynthesizeBattleMarch(32.0f);
            WriteStereoWav(Path.Combine(MusicDir, "ClockworkAether_Battle.wav"), battleStereo);
            WriteStereoWav(Path.Combine(MusicDir, "ClockworkAether_Theme.wav"), battleStereo);

            WriteStereoWav(Path.Combine(SfxDir, "SFX_Victory.wav"), SynthesizeOrchestralFanfare(2.6f, true));
            WriteStereoWav(Path.Combine(SfxDir, "SFX_Defeat.wav"), SynthesizeOrchestralFanfare(2.6f, false));

            AssetDatabase.Refresh();
            Debug.Log("[ArcaneTowers] Regenerated Menu, Battle, Victory & Defeat WAVs with bounded vibrato.");
        }

        public static void GenerateMusicOnly()
        {
            Directory.CreateDirectory(MusicDir);

            WriteStereoWav(Path.Combine(MusicDir, "ClockworkAether_Menu.wav"), SynthesizeMenuOverture(32.0f));

            float[] battleStereo = SynthesizeBattleMarch(32.0f);
            WriteStereoWav(Path.Combine(MusicDir, "ClockworkAether_Battle.wav"), battleStereo);
            WriteStereoWav(Path.Combine(MusicDir, "ClockworkAether_Theme.wav"), battleStereo);

            AssetDatabase.Refresh();
            Debug.Log("[ArcaneTowers] Regenerated Menu & Battle WAV music cleanly.");
        }

        public static void GenerateAllAudio()
        {
            Directory.CreateDirectory(MusicDir);
            Directory.CreateDirectory(SfxDir);

            // 1. Rich 32-second stereo Menu Overture (96 BPM, 16 bars of 4/4 = 40.0s? Let's do 120 BPM = 16 bars = 32.0s exact!)
            WriteStereoWav(Path.Combine(MusicDir, "ClockworkAether_Menu.wav"), SynthesizeMenuOverture(32.0f));

            // 2. Rich 32-second stereo Battle March (120 BPM, 16 bars of 4/4 = 32.0s exact, driving orchestral steampunk)
            float[] battleStereo = SynthesizeBattleMarch(32.0f);
            WriteStereoWav(Path.Combine(MusicDir, "ClockworkAether_Battle.wav"), battleStereo);
            // Keep legacy filename updated to battle march in case anything references it
            WriteStereoWav(Path.Combine(MusicDir, "ClockworkAether_Theme.wav"), battleStereo);

            // 3. Key gameplay SFX (Mono 16-bit PCM + Stereo lush fanfares)
            WriteMonoWav(Path.Combine(SfxDir, "SFX_CardSelect.wav"), SynthesizeClick(0.08f, 920f, 1380f, 0.45f));
            WriteMonoWav(Path.Combine(SfxDir, "SFX_CardDeploy.wav"), SynthesizeDeploy(0.32f));
            WriteMonoWav(Path.Combine(SfxDir, "SFX_MeleeHit.wav"), SynthesizeMeleeHit(0.18f));
            WriteMonoWav(Path.Combine(SfxDir, "SFX_RangedShot.wav"), SynthesizeZap(0.16f, 1180f, 380f, 0.48f));
            WriteMonoWav(Path.Combine(SfxDir, "SFX_TowerShot.wav"), SynthesizeZap(0.24f, 620f, 175f, 0.62f));
            WriteMonoWav(Path.Combine(SfxDir, "SFX_FireballCharge.wav"), SynthesizeFireballCharge(1.50f));
            WriteMonoWav(Path.Combine(SfxDir, "SFX_Fireball.wav"), SynthesizeFireball(0.75f));
            WriteMonoWav(Path.Combine(SfxDir, "SFX_TeslaCharge.wav"), SynthesizeTeslaCharge(1.00f));
            WriteMonoWav(Path.Combine(SfxDir, "SFX_TeslaPulse.wav"), SynthesizeTeslaPulse(0.68f));
            WriteMonoWav(Path.Combine(SfxDir, "SFX_Heal.wav"), SynthesizeHeal(0.65f));
            WriteMonoWav(Path.Combine(SfxDir, "SFX_TowerDestroy.wav"), SynthesizeCollapse(1.00f));
            WriteStereoWav(Path.Combine(SfxDir, "SFX_Victory.wav"), SynthesizeOrchestralFanfare(2.6f, true));
            WriteStereoWav(Path.Combine(SfxDir, "SFX_Defeat.wav"), SynthesizeOrchestralFanfare(2.6f, false));
            WriteStereoWav(Path.Combine(SfxDir, "SFX_Draw.wav"), SynthesizeOrchestralDraw(2.2f));
            WriteMonoWav(Path.Combine(SfxDir, "SFX_InvalidClick.wav"), SynthesizeClick(0.11f, 240f, 150f, 0.5f));

            AssetDatabase.Refresh();
            Debug.Log("[ArcaneTowers] Generated lush stereo Steampunk Menu & Battle music and 13 SFX WAV files.");
        }

        public static AudioClip LoadMusic(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{MusicDir}/{fileName}");
        }

        public static AudioClip LoadSfx(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxDir}/{fileName}");
        }

        // =========================================================================
        // 1. MENU OVERTURE (32s Stereo, 16 bars, 120 BPM, D Harmonic Minor)
        // Grand Victorian Clockwork Organ + Expressive Violin/Celesta Lead +
        // Harpsichord Counter-Arpeggio + Warm Cello Bass + Stereo Hall Reverb
        // =========================================================================
        private static float[] SynthesizeMenuOverture(float duration)
        {
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] left = new float[frames];
            float[] right = new float[frames];

            // 16-bar rich baroque-steampunk progression (2.0s per bar = 32.0s exact)
            // Section A (bars 0-7): Dm - Bb - Gm - A7 - Dm - C - Bb - A7
            // Section B (bars 8-15): F - C - Gm - Dm - Bb - Gm - Edim7 - A7
            int[] bassMidi = { 38, 34, 31, 33, 38, 36, 34, 33, 41, 36, 31, 38, 34, 31, 40, 33 };
            int[][] chords =
            {
                new[] { 50, 53, 57, 62 }, // Dm
                new[] { 46, 50, 53, 58 }, // Bb
                new[] { 43, 46, 50, 55 }, // Gm
                new[] { 45, 49, 52, 57 }, // A
                new[] { 50, 53, 57, 62 }, // Dm
                new[] { 48, 52, 55, 60 }, // C
                new[] { 46, 50, 53, 58 }, // Bb
                new[] { 45, 49, 55, 57 }, // A7
                new[] { 53, 57, 60, 65 }, // F
                new[] { 48, 52, 55, 60 }, // C
                new[] { 43, 46, 50, 55 }, // Gm
                new[] { 50, 53, 57, 62 }, // Dm
                new[] { 46, 50, 53, 58 }, // Bb
                new[] { 43, 46, 50, 55 }, // Gm
                new[] { 52, 55, 58, 64 }, // Edim7
                new[] { 45, 49, 55, 57 }  // A7
            };

            // Memorable lyrical steampunk melody (2 notes per bar = 32 half-note slots, -1 = rest/hold)
            int[] melodyMidi =
            {
                69, 65,  70, 69,  67, 65,  64, 61,
                62, 65,  67, 69,  70, 67,  69, -1,
                72, 69,  72, 74,  70, 67,  69, 65,
                70, 69,  67, 65,  64, 67,  69, 61
            };

            // Counter-melody celesta sparkles in Section B
            int[] arpPattern = { 0, 1, 2, 3, 2, 3, 1, 2 };
            System.Random rng = new System.Random(2026);
            float twoPi = Mathf.PI * 2f;

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                int bar = Mathf.Clamp((int)(t / 2.0f), 0, 15);
                float barT = t % 2.0f;
                bool sectionB = bar >= 8;

                // 1. Warm Cello + Pipe Organ Sub-Bass (center-warm)
                float bassF = MidiToFreq(bassMidi[bar]);
                float bassEnv = SmoothBarEnv(barT, 2.0f, 0.08f, 0.12f);
                float cello = (RichSaw(twoPi * bassF * t, 6) * 0.48f
                             + Mathf.Sin(twoPi * bassF * 0.5f * t) * 0.35f) * bassEnv * 0.24f;

                // 2. Cathedral Pipe Organ / Warm Strings Chord Pad (clean stereo detuned chorus, no FM phase drift)
                float padL = 0f;
                float padR = 0f;
                float padEnv = SmoothBarEnv(barT, 2.0f, 0.18f, 0.16f) * (sectionB ? 1.15f : 0.92f);
                for (int c = 0; c < 4; c++)
                {
                    float cf = MidiToFreq(chords[bar][c]);
                    float detune = 1.0f + (c - 1.5f) * 0.0022f;
                    float vL = PipeOrganWave(twoPi * cf * detune * t);
                    float vR = PipeOrganWave(twoPi * cf * (2f - detune) * t);
                    padL += vL * 0.055f;
                    padR += vR * 0.055f;
                }
                padL *= padEnv;
                padR *= padEnv;

                // 3. Expressive Bowed Violin / Brass Lead Melody (1.0s per half-note, bounded phase vibrato)
                int melIdx = Mathf.Clamp((int)(t / 1.0f), 0, melodyMidi.Length - 1);
                float melT = t % 1.0f;
                float lead = 0f;
                if (melodyMidi[melIdx] > 0)
                {
                    float mf = MidiToFreq(melodyMidi[melIdx]);
                    float vibDepth = Mathf.Clamp01(melT * 2.2f) * 0.0042f;
                    float vibPhase = (mf * vibDepth / 5.4f) * Mathf.Sin(twoPi * 5.4f * melT);
                    float melPhase = twoPi * mf * melT + vibPhase;
                    float melEnv = Mathf.Clamp01(melT / 0.09f) * Mathf.Exp(-melT * 1.15f) * Mathf.Clamp01((1.0f - melT) / 0.07f);
                    lead = (RichSaw(melPhase, 7) * 0.55f + Mathf.Sin(melPhase * 2f) * 0.22f)
                         * melEnv * (sectionB ? 0.21f : 0.17f);
                }

                // 4. Harpsichord / Clockwork Music-Box 8th-note Arpeggio (panned alternating stereo)
                int step = (int)(barT / 0.25f);
                float stepT = barT % 0.25f;
                int noteSlot = arpPattern[step % 8];
                float arpF = MidiToFreq(chords[bar][noteSlot] + (sectionB && step % 2 == 1 ? 12 : 0));
                float arpEnv = Mathf.Clamp01(stepT * 220f) * Mathf.Exp(-stepT * 10.5f);
                float harp = (Mathf.Sin(twoPi * arpF * t) * 0.52f
                            + Mathf.Sin(twoPi * arpF * 2f * t) * 0.28f
                            + Mathf.Sin(twoPi * arpF * 3f * t) * 0.14f
                            + Mathf.Sin(twoPi * arpF * 4f * t) * 0.06f) * arpEnv * 0.17f;
                float arpPan = (step % 2 == 0) ? 0.34f : 0.66f;

                // 5. Gentle Brass Clockwork Escapement Tick-Tock + Soft Timpani Swell on bar 0, 4, 8, 12
                float tickT = t % 0.5f;
                bool isTick = ((int)(t / 0.5f) % 2) == 0;
                float tickFreq = isTick ? 2100f : 1580f;
                float tickEnv = Mathf.Exp(-tickT * 95f);
                float tick = (Mathf.Sin(twoPi * tickFreq * tickT) * 0.65f + ((float)rng.NextDouble() * 2f - 1f) * 0.22f)
                           * tickEnv * 0.048f;

                float timp = 0f;
                if (bar % 4 == 0 && barT < 0.7f)
                {
                    float tf = Mathf.Lerp(bassF * 1.12f, bassF, Mathf.Clamp01(barT * 8f));
                    timp = Mathf.Sin(twoPi * tf * barT) * Mathf.Exp(-barT * 4.2f) * Mathf.Clamp01(barT * 120f) * 0.16f;
                }

                // Mix stereo channels
                float edge = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((duration - t) / 0.03f);
                left[i] = (cello + padL + lead * 0.85f + harp * (1f - arpPan) * 1.4f + tick * (isTick ? 0.8f : 0.4f) + timp) * edge;
                right[i] = (cello + padR + lead * 1.05f + harp * arpPan * 1.4f + tick * (isTick ? 0.4f : 0.8f) + timp) * edge;
            }

            ApplyStereoReverb(left, right, 0.28f);
            return InterleaveAndMaster(left, right, 0.88f);
        }

        // =========================================================================
        // 2. BATTLE MARCH (32s Stereo, 16 bars, 120 BPM, Driving Arcane Steampunk)
        // Booming Timpani + Anvil/Snare Percussion + 16th-note Cello Spiccato +
        // Heroic Brass Horn Lead + Clockwork Harpsichord + Stereo Hall Reverb
        // =========================================================================
        private static float[] SynthesizeBattleMarch(float duration)
        {
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] left = new float[frames];
            float[] right = new float[frames];

            // 16-bar intense heroic progression (2.0s/bar = 32.0s exact):
            // A (0-3): Dm - Bb - C - A7
            // A' (4-7): Dm - F - Gm - A7
            // B (8-11): Bb - C - Dm - F
            // C Climax (12-15): Gm - Dm - Bb - A7 (with rising brass fanfare)
            int[] bassMidi = { 38, 34, 36, 33, 38, 41, 31, 33, 34, 36, 38, 41, 31, 38, 34, 33 };
            int[][] chords =
            {
                new[] { 50, 53, 57, 62 }, // Dm
                new[] { 46, 50, 53, 58 }, // Bb
                new[] { 48, 52, 55, 60 }, // C
                new[] { 45, 49, 52, 57 }, // A
                new[] { 50, 53, 57, 62 }, // Dm
                new[] { 53, 57, 60, 65 }, // F
                new[] { 43, 46, 50, 55 }, // Gm
                new[] { 45, 49, 55, 57 }, // A7
                new[] { 46, 50, 53, 58 }, // Bb
                new[] { 48, 52, 55, 60 }, // C
                new[] { 50, 53, 57, 62 }, // Dm
                new[] { 53, 57, 60, 65 }, // F
                new[] { 43, 46, 50, 55 }, // Gm
                new[] { 50, 53, 57, 62 }, // Dm
                new[] { 46, 50, 53, 58 }, // Bb
                new[] { 45, 49, 55, 57 }  // A7
            };

            // Rhythmic spiccato accents across 16th-note subdivisions (0.125s per 16th at 120 BPM)
            float[] spiccatoPattern = { 1.0f, 0.42f, 0.68f, 0.45f, 0.92f, 0.40f, 0.72f, 0.48f,
                                        1.0f, 0.45f, 0.75f, 0.45f, 0.88f, 0.50f, 0.80f, 0.55f };
            // Timpani hits on beats (0, 0.75, 1.0, 1.5, 1.75 in seconds per 2.0s bar)
            float[] timpaniTimes = { 0.0f, 0.75f, 1.0f, 1.5f, 1.75f };
            float[] timpaniAccents = { 1.0f, 0.65f, 0.85f, 0.60f, 0.78f };

            System.Random rng = new System.Random(7070);
            float twoPi = Mathf.PI * 2f;

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                int bar = Mathf.Clamp((int)(t / 2.0f), 0, 15);
                float barT = t % 2.0f;
                bool climax = bar >= 8;

                // 1. Driving 16th-note Spiccato Low Strings / Cello Ostinato
                int sub16 = Mathf.Clamp((int)(barT / 0.125f), 0, 15);
                float subT = barT % 0.125f;
                float spiccF = MidiToFreq(bassMidi[bar] + (sub16 % 4 == 2 ? 12 : (sub16 % 4 == 3 ? 7 : 0)));
                float spiccEnv = Mathf.Clamp01(subT * 180f) * Mathf.Exp(-subT * 18f) * spiccatoPattern[sub16];
                float spiccato = RichSaw(twoPi * spiccF * t, 6) * spiccEnv * 0.23f;

                // 2. Sustained Sub-Brass / Bass Drone foundation
                float bassF = MidiToFreq(bassMidi[bar]);
                float subBass = (Mathf.Sin(twoPi * bassF * t) * 0.6f + Mathf.Sin(twoPi * bassF * 0.5f * t) * 0.4f)
                              * SmoothBarEnv(barT, 2.0f, 0.05f, 0.08f) * 0.17f;

                // 3. Stereo Orchestral Brass & Strings Chord Hits (on beats 1 and 3, swelling in climax)
                float padL = 0f;
                float padR = 0f;
                float halfBarT = barT % 1.0f;
                float stabEnv = Mathf.Clamp01(halfBarT * 45f) * Mathf.Lerp(1.0f, 0.52f, halfBarT);
                for (int c = 0; c < 4; c++)
                {
                    float cf = MidiToFreq(chords[bar][c]);
                    float det = 1f + (c - 1.5f) * 0.0026f;
                    padL += BrassHornWave(twoPi * cf * det * t) * 0.044f;
                    padR += BrassHornWave(twoPi * cf * (2f - det) * t) * 0.044f;
                }
                float padMult = stabEnv * (climax ? 1.18f : 0.88f);
                padL *= padMult;
                padR *= padMult;

                // 4. Battle lead instrument intentionally omitted per user preference
                float leadL = 0f;
                float leadR = 0f;

                // 5. Clockwork Harpsichord / Steampunk Mechanical Counter-Arp (8th notes)
                int step8 = (int)(barT / 0.25f);
                float step8T = barT % 0.25f;
                float arpF = MidiToFreq(chords[bar][(step8 + bar) % 4] + 12);
                float arpEnv = Mathf.Clamp01(step8T * 240f) * Mathf.Exp(-step8T * 13.5f);
                float arp = (Mathf.Sin(twoPi * arpF * t) * 0.55f + Mathf.Sin(twoPi * arpF * 2f * t) * 0.30f + Mathf.Sin(twoPi * arpF * 3f * t) * 0.15f)
                          * arpEnv * (climax ? 0.14f : 0.10f);
                float arpPan = (step8 % 2 == 0) ? 0.25f : 0.75f;

                // 6. Percussion: Booming Timpani + Steampunk Military Snare/Piston + Metallic Anvil!
                float percL = 0f;
                float percR = 0f;
                float white = (float)rng.NextDouble() * 2f - 1f;

                // Timpani
                for (int k = 0; k < timpaniTimes.Length; k++)
                {
                    float dt = barT - timpaniTimes[k];
                    if (dt >= 0f && dt < 0.38f)
                    {
                        float tf = Mathf.Lerp(bassF * 1.35f, bassF * 0.85f, Mathf.Clamp01(dt * 14f));
                        float te = Mathf.Clamp01(dt * 260f) * Mathf.Exp(-dt * 9.5f) * timpaniAccents[k];
                        float hit = Mathf.Sin(twoPi * tf * dt) * te * 0.26f;
                        percL += hit;
                        percR += hit;
                    }
                }

                // Military Snare / Steam Piston on beats 2 & 4 (0.5s & 1.5s) + syncopated ghost on 1.75s
                float snareDt = (barT >= 1.5f) ? (barT - 1.5f) : (barT >= 0.5f ? barT - 0.5f : -1f);
                if (snareDt >= 0f && snareDt < 0.16f)
                {
                    float se = Mathf.Exp(-snareDt * 28f);
                    float body = Mathf.Sin(twoPi * 195f * snareDt) * Mathf.Exp(-snareDt * 40f) * 0.12f;
                    float sizzle = white * se * 0.14f;
                    percL += (body + sizzle) * 0.92f;
                    percR += (body + sizzle) * 1.08f;
                }

                // Brass Anvil Clang on bar starts in Section B/C (bars 8, 10, 12, 14)
                if (climax && bar % 2 == 0 && barT < 0.35f)
                {
                    float ae = Mathf.Exp(-barT * 14f) * Mathf.Clamp01(barT * 300f);
                    float anvil = (Mathf.Sin(twoPi * 1046f * barT) * 0.45f
                                 + Mathf.Sin(twoPi * 1568f * barT) * 0.32f
                                 + Mathf.Sin(twoPi * 2410f * barT) * 0.23f) * ae * 0.11f;
                    percL += anvil * 0.7f;
                    percR += anvil * 1.3f;
                }

                // Crisp clockwork hi-hat tick every 8th note
                float hatEnv = Mathf.Exp(-step8T * 75f);
                float hat = white * hatEnv * 0.045f;

                float edge = Mathf.Clamp01(t / 0.025f) * Mathf.Clamp01((duration - t) / 0.025f);
                left[i] = (spiccato * 1.08f + subBass + padL + leadL + arp * (1f - arpPan) * 1.4f + percL + hat * 0.7f) * edge;
                right[i] = (spiccato * 0.92f + subBass + padR + leadR + arp * arpPan * 1.4f + percR + hat * 1.3f) * edge;
            }

            ApplyStereoReverb(left, right, 0.22f);
            return InterleaveAndMaster(left, right, 0.90f);
        }

        // =========================================================================
        // 3. LUSH STEREO END-OF-MATCH FANFARES & FIREBALL GEAR CHARGE SFX
        // =========================================================================
        private static float[] SynthesizeOrchestralFanfare(float duration, bool victory)
        {
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] left = new float[frames];
            float[] right = new float[frames];
            float twoPi = Mathf.PI * 2f;

            // Victory: triumphant D major brass fanfare (D4 - F#4 - A4 - D5 with full D major chord!)
            // Defeat: solemn D minor descending brass elegy (D4 - C4 - Bb3 - A3 with Dm/A chord)
            int[] notes = victory ? new[] { 62, 66, 69, 74 } : new[] { 62, 60, 58, 57 };
            float[] starts = victory ? new[] { 0.00f, 0.20f, 0.40f, 0.65f } : new[] { 0.00f, 0.32f, 0.66f, 1.02f };
            int[] finalChord = victory ? new[] { 50, 57, 62, 66, 69, 74 } : new[] { 38, 45, 50, 53, 57 };

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float sL = 0f;
                float sR = 0f;

                for (int n = 0; n < notes.Length; n++)
                {
                    float lt = t - starts[n];
                    if (lt < 0f) continue;
                    bool last = n == notes.Length - 1;
                    float decay = last ? 1.15f : 3.8f;
                    float env = Mathf.Clamp01(lt / 0.03f) * Mathf.Exp(-lt * decay);
                    float f = MidiToFreq(notes[n]);
                    float vibDepth = last ? 0.0035f : 0.0012f;
                    float vibPhase = (f * vibDepth / 5.2f) * Mathf.Sin(twoPi * 5.2f * lt);
                    sL += BrassHornWave(twoPi * f * lt + vibPhase) * env * 0.24f;
                    sR += BrassHornWave(twoPi * f * 1.003f * lt + vibPhase) * env * 0.24f;
                }

                // Lush sustained final chord + timpani boom
                float chordStart = starts[notes.Length - 1];
                if (t >= chordStart)
                {
                    float ct = t - chordStart;
                    float cEnv = Mathf.Clamp01(ct / 0.08f) * Mathf.Exp(-ct * 1.05f);
                    for (int c = 0; c < finalChord.Length; c++)
                    {
                        float cf = MidiToFreq(finalChord[c]);
                        float det = 1f + (c - 2.5f) * 0.002f;
                        sL += PipeOrganWave(twoPi * cf * det * ct) * cEnv * 0.085f;
                        sR += PipeOrganWave(twoPi * cf * (2f - det) * ct) * cEnv * 0.085f;
                    }

                    // Timpani accent on chord arrival
                    float timpF = Mathf.Lerp(victory ? 160f : 110f, victory ? 73.4f : 55f, Mathf.Clamp01(ct * 8f));
                    float timp = Mathf.Sin(twoPi * timpF * ct) * Mathf.Exp(-ct * 3.8f) * Mathf.Clamp01(ct * 140f) * 0.28f;
                    sL += timp;
                    sR += timp;
                }

                float tailFade = Mathf.Clamp01((duration - t) / 0.15f);
                left[i] = sL * tailFade;
                right[i] = sR * tailFade;
            }

            ApplyStereoReverb(left, right, 0.36f);
            return InterleaveAndMaster(left, right, 0.92f);
        }

        private static float[] SynthesizeOrchestralDraw(float duration)
        {
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] left = new float[frames];
            float[] right = new float[frames];
            float twoPi = Mathf.PI * 2f;
            int[] chord = { 45, 50, 57, 62, 64 }; // Dsus2 mysterious brass bell

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Clamp01(t / 0.04f) * Mathf.Exp(-t * 1.4f);
                float sL = 0f;
                float sR = 0f;
                for (int c = 0; c < chord.Length; c++)
                {
                    float f = MidiToFreq(chord[c]);
                    sL += (Mathf.Sin(twoPi * f * t) * 0.6f + BrassHornWave(twoPi * f * 1.002f * t) * 0.35f) * env * 0.13f;
                    sR += (Mathf.Sin(twoPi * f * 1.003f * t) * 0.6f + BrassHornWave(twoPi * f * 0.998f * t) * 0.35f) * env * 0.13f;
                }
                float tail = Mathf.Clamp01((duration - t) / 0.15f);
                left[i] = sL * tail;
                right[i] = sR * tail;
            }

            ApplyStereoReverb(left, right, 0.35f);
            return InterleaveAndMaster(left, right, 0.90f);
        }

        /// <summary>
        /// 1.5s spinning mechanical gear wind-up + accelerating ratchet clicks + rising molten steam pressure.
        /// </summary>
        private static float[] SynthesizeFireballCharge(float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[count];
            System.Random rng = new System.Random(5150);
            float twoPi = Mathf.PI * 2f;
            float phase = 0f;
            float clickPhase = 0f;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count; // 0 -> 1 over 1.5s
                // Rising turbine/aether pitch
                float turbineFreq = Mathf.Lerp(140f, 640f, u * u);
                phase += twoPi * turbineFreq / SampleRate;
                float turbine = (Mathf.Sin(phase) * 0.5f + Mathf.Sin(phase * 2f) * 0.25f) * (0.14f + 0.32f * u);

                // Accelerating gear ratchet ticks (from 4 Hz up to 16 Hz)
                float clickRate = Mathf.Lerp(4.5f, 16.0f, u);
                clickPhase += clickRate / SampleRate;
                float tickLocal = clickPhase % 1f;
                float tickEnv = Mathf.Exp(-tickLocal * 42f);
                float tickTone = Mathf.Lerp(1100f, 2200f, u);
                float click = Mathf.Sin(twoPi * tickTone * (tickLocal / clickRate)) * tickEnv * (0.22f + 0.18f * u);

                // Rising filtered steam hiss
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp += Mathf.Lerp(0.06f, 0.26f, u) * (n - lp);
                float hiss = lp * (0.12f + 0.38f * u * u);

                float env = Mathf.Clamp01(u * 25f) * Mathf.Clamp01((1f - u) * 30f);
                buf[i] = Mathf.Clamp((turbine + click + hiss) * env * 0.78f, -0.92f, 0.92f);
            }

            return buf;
        }

        private static float[] SynthesizeTeslaCharge(float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[count];
            System.Random rng = new System.Random(3344);
            float twoPi = Mathf.PI * 2f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float humFreq = Mathf.Lerp(180f, 920f, u * u);
                phase += twoPi * humFreq / SampleRate;
                float hum = (Mathf.Sin(phase) * 0.45f + Mathf.Sign(Mathf.Sin(phase * 2f)) * 0.18f) * (0.15f + 0.35f * u);
                float crackle = rng.NextDouble() < (0.006 + 0.025 * u) ? ((float)rng.NextDouble() * 2f - 1f) * 0.55f : 0f;
                float env = Mathf.Clamp01(u * 20f) * Mathf.Clamp01((1f - u) * 25f);
                buf[i] = Mathf.Clamp((hum + crackle) * env * 0.75f, -0.92f, 0.92f);
            }
            return buf;
        }

        private static float[] SynthesizeTeslaPulse(float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[count];
            System.Random rng = new System.Random(8899);
            float twoPi = Mathf.PI * 2f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float freq = Mathf.Lerp(1450f, 110f, Mathf.Pow(u, 0.45f));
                phase += twoPi * freq / SampleRate;
                float zap = (Mathf.Sin(phase) * 0.55f + Mathf.Sign(Mathf.Sin(phase * 1.5f)) * 0.25f) * Mathf.Exp(-u * 4.2f);
                float crackle = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-u * 7.5f) * (Mathf.Sin(u * 90f) > 0.2f ? 0.55f : 0.15f);
                float sub = Mathf.Sin(twoPi * Mathf.Lerp(120f, 42f, u) * u * duration) * Mathf.Exp(-u * 5.0f) * 0.5f;
                float env = Mathf.Clamp01(u * 60f) * Mathf.Pow(1f - u, 1.15f);
                buf[i] = Mathf.Clamp((zap + crackle + sub) * env * 0.88f, -0.95f, 0.95f);
            }
            return buf;
        }

        // =========================================================================
        // 4. DSP SYNTHESIS HELPERS (Harmonic Waves, Stereo Reverb, Mastering)
        // =========================================================================
        private static float MidiToFreq(int midi)
        {
            return 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        }

        private static float RichSaw(float phase, int harmonics)
        {
            float sum = 0f;
            for (int h = 1; h <= harmonics; h++)
            {
                sum += Mathf.Sin(phase * h) / (h * (1f + 0.08f * h));
            }
            return sum * 0.62f;
        }

        private static float PipeOrganWave(float phase)
        {
            return Mathf.Sin(phase) * 0.48f
                 + Mathf.Sin(phase * 2f) * 0.26f
                 + Mathf.Sin(phase * 3f) * 0.14f
                 + Mathf.Sin(phase * 4f) * 0.09f
                 + Mathf.Sin(phase * 6f) * 0.04f;
        }

        private static float BrassHornWave(float phase)
        {
            float raw = Mathf.Sin(phase) * 0.56f
                      + Mathf.Sin(phase * 2f) * 0.34f
                      + Mathf.Sin(phase * 3f) * 0.22f
                      + Mathf.Sin(phase * 4f) * 0.12f
                      + Mathf.Sin(phase * 5f) * 0.06f;
            return (float)Math.Tanh(raw * 1.15f);
        }

        private static float SmoothBarEnv(float barT, float barDur, float attack, float release)
        {
            float a = Mathf.Clamp01(barT / attack);
            float r = Mathf.Clamp01((barDur - barT) / release);
            return a * r;
        }

        private static void ApplyStereoReverb(float[] left, float[] right, float wet)
        {
            int n = left.Length;
            int[] dL = { 1687, 2243, 3089, 4127 };
            int[] dR = { 1741, 2311, 3163, 4219 };
            float[] fb = { 0.42f, 0.38f, 0.34f, 0.29f };

            float[] revL = new float[n];
            float[] revR = new float[n];

            for (int tap = 0; tap < dL.Length; tap++)
            {
                int dl = dL[tap];
                int dr = dR[tap];
                float g = fb[tap];
                float lpL = 0f;
                float lpR = 0f;

                for (int i = 0; i < n; i++)
                {
                    int srcL = i - dl;
                    int srcR = i - dr;
                    float inL = srcL >= 0 ? (left[srcL] + revL[srcL] * g) : 0f;
                    float inR = srcR >= 0 ? (right[srcR] + revR[srcR] * g) : 0f;
                    // Warm hall high-frequency damping
                    lpL += 0.35f * (inL - lpL);
                    lpR += 0.35f * (inR - lpR);
                    revL[i] += lpL * 0.25f;
                    revR[i] += lpR * 0.25f;
                }
            }

            float dry = 1f - wet * 0.35f;
            for (int i = 0; i < n; i++)
            {
                left[i] = left[i] * dry + revL[i] * wet;
                right[i] = right[i] * dry + revR[i] * wet;
            }
        }

        private static float[] InterleaveAndMaster(float[] left, float[] right, float targetPeak)
        {
            int frames = left.Length;
            float peak = 0.001f;
            for (int i = 0; i < frames; i++)
            {
                float aL = Mathf.Abs(left[i]);
                float aR = Mathf.Abs(right[i]);
                if (aL > peak) peak = aL;
                if (aR > peak) peak = aR;
            }

            float gain = targetPeak / peak;
            float[] interleaved = new float[frames * 2];
            for (int i = 0; i < frames; i++)
            {
                interleaved[i * 2] = (float)Math.Tanh(left[i] * gain * 1.05f);
                interleaved[i * 2 + 1] = (float)Math.Tanh(right[i] * gain * 1.05f);
            }
            return interleaved;
        }

        // =========================================================================
        // 5. EXISTING COMBAT SFX SYNTHESIZERS
        // =========================================================================
        private static float[] SynthesizeClick(float duration, float fStart, float fEnd, float amp)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += Mathf.PI * 2f * freq / SampleRate;
                float env = Mathf.Exp(-t * 6.5f) * Mathf.Clamp01(t * 25f);
                buf[i] = (Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2.1f) * 0.3f) * env * amp;
            }
            return buf;
        }

        private static float[] SynthesizeDeploy(float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[count];
            System.Random rng = new System.Random(42);
            float twoPi = Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 7.5f) * Mathf.Clamp01(t * 90f);
                float chime = Mathf.Sin(twoPi * 440f * t) * 0.45f
                            + Mathf.Sin(twoPi * 659.25f * t) * 0.35f
                            + Mathf.Sin(twoPi * 880f * t) * 0.25f;
                float steam = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 16f) * 0.22f;
                buf[i] = Mathf.Clamp((chime * env * 0.55f + steam), -0.95f, 0.95f);
            }
            return buf;
        }

        private static float[] SynthesizeMeleeHit(float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[count];
            System.Random rng = new System.Random(101);
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / duration / SampleRate;
                float freq = Mathf.Lerp(210f, 65f, t);
                phase += Mathf.PI * 2f * freq / SampleRate;
                float env = Mathf.Exp(-t * 8f);
                float thud = Mathf.Sin(phase) * 0.65f;
                float clang = Mathf.Sin(phase * 4.7f) * Mathf.Exp(-t * 15f) * 0.35f;
                float noise = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 18f) * 0.35f;
                buf[i] = Mathf.Clamp((thud + clang + noise) * env * 0.72f, -0.95f, 0.95f);
            }
            return buf;
        }

        private static float[] SynthesizeZap(float duration, float fStart, float fEnd, float amp)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float freq = Mathf.Lerp(fStart, fEnd, Mathf.Pow(u, 0.6f));
                phase += Mathf.PI * 2f * freq / SampleRate;
                float env = Mathf.Exp(-u * 5.2f) * Mathf.Clamp01(u * 40f);
                float wave = Mathf.Sin(phase) * 0.65f + Mathf.Sign(Mathf.Sin(phase * 1.5f)) * 0.12f;
                buf[i] = Mathf.Clamp(wave * env * amp, -0.95f, 0.95f);
            }
            return buf;
        }

        private static float[] SynthesizeFireball(float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[count];
            System.Random rng = new System.Random(777);
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                float alpha = Mathf.Lerp(0.22f, 0.035f, u);
                lp = lp + alpha * (noise - lp);

                float freq = Mathf.Lerp(145f, 36f, u);
                phase += Mathf.PI * 2f * freq / SampleRate;
                float boom = Mathf.Sin(phase) * Mathf.Exp(-u * 4.2f) * 0.80f;
                float env = Mathf.Clamp01(u * 35f) * Mathf.Pow(1f - u, 1.35f);
                buf[i] = Mathf.Clamp((boom + lp * 1.75f) * env * 0.90f, -0.95f, 0.95f);
            }
            return buf;
        }

        private static float[] SynthesizeHeal(float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[count];
            float[] freqs = { 523.25f, 659.25f, 783.99f, 1046.50f };
            float twoPi = Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float sample = 0f;
                for (int n = 0; n < freqs.Length; n++)
                {
                    float start = n * 0.08f;
                    if (t < start) continue;
                    float lt = t - start;
                    float env = Mathf.Exp(-lt * 4.8f) * Mathf.Clamp01(lt * 80f);
                    sample += Mathf.Sin(twoPi * freqs[n] * lt) * env * 0.25f;
                }
                buf[i] = Mathf.Clamp(sample * 0.85f, -0.95f, 0.95f);
            }
            return buf;
        }

        private static float[] SynthesizeCollapse(float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] buf = new float[count];
            System.Random rng = new System.Random(909);
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp += Mathf.Lerp(0.15f, 0.025f, u) * (n - lp);
                phase += Mathf.PI * 2f * Mathf.Lerp(110f, 32f, u) / SampleRate;
                float crackle = (u < 0.4f && rng.NextDouble() < 0.008) ? 0.5f : 0f;
                float env = Mathf.Clamp01(u * 40f) * Mathf.Pow(1f - u, 1.3f);
                buf[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.6f + lp * 2.1f + crackle) * env * 0.9f, -0.95f, 0.95f);
            }
            return buf;
        }

        private static void WriteMonoWav(string filePath, float[] samples)
        {
            WriteWavInternal(filePath, samples, 1);
        }

        private static void WriteStereoWav(string filePath, float[] interleavedSamples)
        {
            WriteWavInternal(filePath, interleavedSamples, 2);
        }

        private static void WriteWavInternal(string filePath, float[] samples, short channels)
        {
            using FileStream fs = new FileStream(filePath, FileMode.Create);
            using BinaryWriter bw = new BinaryWriter(fs);

            short blockAlign = (short)(channels * 2);
            int byteRate = SampleRate * blockAlign;
            int subChunk2Size = samples.Length * 2;

            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + subChunk2Size);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write(channels);
            bw.Write(SampleRate);
            bw.Write(byteRate);
            bw.Write(blockAlign);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(subChunk2Size);

            for (int i = 0; i < samples.Length; i++)
            {
                short val = (short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
                bw.Write(val);
            }
        }
    }
}
