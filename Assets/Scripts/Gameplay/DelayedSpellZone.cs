using System;
using ArcaneTowers.Audio;
using ArcaneTowers.Data;
using UnityEngine;

namespace ArcaneTowers.Gameplay
{
    /// <summary>
    /// Spinning steampunk telegraph gear zone for delayed spells:
    /// - Steam Engine ("Паровий двигун", 1.5s): starts cool light-gray steel, heats up to molten orange,
    ///   and glows intense red right before exploding.
    /// - Tesla Pulse ("Тесла імпульс", 1.0s): charges in vivid electric turquoise with crackling sparks
    ///   before unleashing a 20%-max-HP + 2s stun shockwave.
    /// </summary>
    public class DelayedSpellZone : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer gearRenderer;
        [SerializeField] private SpriteRenderer innerFillRenderer;
        [SerializeField] private ParticleSystem chargeSparks;

        [Header("Steam Engine Heat-Up Colors")]
        [SerializeField] private Color steamColdColor = new Color(0.76f, 0.78f, 0.82f, 0.92f);
        [SerializeField] private Color steamWarmOrangeColor = new Color(1.00f, 0.50f, 0.10f, 0.96f);
        [SerializeField] private Color steamCriticalRedColor = new Color(0.98f, 0.12f, 0.08f, 1.00f);

        [Header("Tesla Pulse Turquoise Colors")]
        [SerializeField] private Color teslaStartColor = new Color(0.55f, 0.95f, 0.94f, 0.88f);
        [SerializeField] private Color teslaPeakColor = new Color(0.06f, 0.96f, 0.90f, 1.00f);

        private float delay = 1.5f;
        private float elapsed;
        private float targetDiameter = 2.52f;
        private SpellEffectType effectMode = SpellEffectType.DamageEnemies;
        private Action onDetonate;
        private bool detonated;

        public float RemainingDelay => Mathf.Max(0f, delay - elapsed);
        public bool HasDetonated => detonated;
        public SpellEffectType EffectMode => effectMode;

        public void Initialize(float radius, float castDelay, SpellEffectType mode, Action detonateCallback)
        {
            targetDiameter = Mathf.Max(0.2f, radius * 2f);
            delay = Mathf.Max(0.05f, castDelay);
            effectMode = mode;
            onDetonate = detonateCallback;
            elapsed = 0f;
            detonated = false;

            transform.localScale = Vector3.one * targetDiameter;

            bool isTesla = effectMode == SpellEffectType.TeslaPulse;

            if (gearRenderer != null)
            {
                gearRenderer.color = isTesla ? teslaStartColor : steamColdColor;
                gearRenderer.transform.localRotation = Quaternion.identity;
            }

            if (innerFillRenderer != null)
            {
                Color c = isTesla ? teslaStartColor : steamColdColor;
                innerFillRenderer.color = new Color(c.r, c.g, c.b, 0.14f);
                innerFillRenderer.transform.localScale = Vector3.one * 0.14f;
            }

            if (chargeSparks != null)
            {
                var main = chargeSparks.main;
                main.startColor = isTesla
                    ? new ParticleSystem.MinMaxGradient(new Color(0.65f, 1f, 1f, 1f), new Color(0.06f, 0.92f, 0.88f, 1f))
                    : new ParticleSystem.MinMaxGradient(new Color(1f, 0.88f, 0.35f, 1f), new Color(1f, 0.22f, 0.08f, 1f));
                chargeSparks.Play();
            }

            AudioManager.Instance?.PlaySfx(isTesla ? SfxType.TeslaCharge : SfxType.FireballCharge);
        }

        private void Update()
        {
            if (detonated)
            {
                return;
            }

            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / delay);
            bool isTesla = effectMode == SpellEffectType.TeslaPulse;

            // Spin mechanical gear faster as detonation approaches
            float spinSpeed = isTesla ? Mathf.Lerp(140f, 440f, u * u) : Mathf.Lerp(95f, 360f, u * u);
            if (gearRenderer != null)
            {
                gearRenderer.transform.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);
                gearRenderer.color = EvaluateGearColor(u, isTesla);
            }

            // Inner charge ring smoothly fills from 14% -> 98% of exact blast radius
            if (innerFillRenderer != null)
            {
                float fillScale = Mathf.Lerp(0.14f, 0.98f, u);
                innerFillRenderer.transform.localScale = Vector3.one * fillScale;
                Color c = EvaluateFillColor(u, isTesla);
                innerFillRenderer.color = new Color(c.r, c.g, c.b, Mathf.Lerp(0.16f, 0.46f, u));
            }

            if (elapsed >= delay)
            {
                detonated = true;
                onDetonate?.Invoke();
                Destroy(gameObject);
            }
        }

        private Color EvaluateGearColor(float u, bool isTesla)
        {
            if (isTesla)
            {
                Color baseCol = Color.Lerp(teslaStartColor, teslaPeakColor, u);
                float flicker = (0.5f + 0.5f * Mathf.Sin(elapsed * 42f)) * (0.20f + 0.25f * u);
                return Color.Lerp(baseCol, Color.white, flicker);
            }

            // Steam Engine: light-gray (0..0.55) -> molten orange (0.55) -> blazing red (1.0)
            Color heat = u < 0.55f
                ? Color.Lerp(steamColdColor, steamWarmOrangeColor, u / 0.55f)
                : Color.Lerp(steamWarmOrangeColor, steamCriticalRedColor, (u - 0.55f) / 0.45f);

            float flash = u > 0.72f ? (0.5f + 0.5f * Mathf.Sin(elapsed * 34f)) * 0.28f : 0f;
            return Color.Lerp(heat, Color.white, flash);
        }

        private Color EvaluateFillColor(float u, bool isTesla)
        {
            if (isTesla)
            {
                return Color.Lerp(teslaStartColor, teslaPeakColor, u);
            }

            return u < 0.55f
                ? Color.Lerp(steamColdColor, steamWarmOrangeColor, u / 0.55f)
                : Color.Lerp(steamWarmOrangeColor, steamCriticalRedColor, (u - 0.55f) / 0.45f);
        }
    }
}
