using UnityEngine;

namespace ArcaneTowers.Gameplay
{
    /// <summary>
    /// Self-cleaning multi-layer 2D VFX controller (expanding shockwave ring + multiple ParticleSystem layers
    /// such as fiery core sparks, smoke plumes, debris, and healing crosses).
    /// </summary>
    public class BurstVFX : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer ringRenderer;
        [SerializeField] private SpriteRenderer flashRenderer;
        [SerializeField] private ParticleSystem[] particleLayers;
        [SerializeField] private bool tintFirstParticleLayer = true;
        [SerializeField] private float duration = 0.65f;
        [SerializeField] private float startScale = 0.35f;
        [SerializeField] private float endScale = 1.6f;

        private float elapsed;
        private Color baseColor = Color.white;
        private float activeStartScale;
        private float activeEndScale;

        public void Initialize(Color tint, float scaleMultiplier = 1f)
        {
            baseColor = tint;
            activeStartScale = startScale * scaleMultiplier;
            activeEndScale = endScale * scaleMultiplier;

            if (ringRenderer != null)
            {
                ringRenderer.color = tint;
                ringRenderer.transform.localScale = Vector3.one * activeStartScale;
            }

            if (flashRenderer != null)
            {
                flashRenderer.color = new Color(1f, 0.96f, 0.85f, 0.9f);
                flashRenderer.transform.localScale = Vector3.one * (activeStartScale * 1.15f);
            }

            if (particleLayers != null)
            {
                for (int i = 0; i < particleLayers.Length; i++)
                {
                    ParticleSystem ps = particleLayers[i];
                    if (ps == null) continue;
                    if (i == 0 && tintFirstParticleLayer)
                    {
                        ParticleSystem.MainModule main = ps.main;
                        main.startColor = tint;
                    }
                    ps.Play();
                }
            }

            elapsed = 0f;
            Destroy(gameObject, Mathf.Max(duration + 0.55f, 1.35f));
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
            float easeOut = 1f - (1f - t) * (1f - t);

            if (ringRenderer != null)
            {
                float s = Mathf.Lerp(activeStartScale, activeEndScale, easeOut);
                ringRenderer.transform.localScale = Vector3.one * s;
                ringRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - t));
            }

            if (flashRenderer != null)
            {
                float ft = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration * 0.38f));
                float fs = Mathf.Lerp(activeStartScale * 0.9f, activeEndScale * 0.72f, ft);
                flashRenderer.transform.localScale = Vector3.one * fs;
                flashRenderer.color = new Color(1f, 0.95f, 0.82f, 0.92f * (1f - ft));
            }
        }
    }
}
