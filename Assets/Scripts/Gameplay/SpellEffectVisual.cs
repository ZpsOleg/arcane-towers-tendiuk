using UnityEngine;

namespace ArcaneTowers.Gameplay
{
    /// <summary>
    /// Visual feedback for area spells. Diameter matches exact 2 * radius in world units.
    /// </summary>
    public class SpellEffectVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer ringRenderer;
        [SerializeField] private SpriteRenderer fillRenderer;
        [SerializeField] private float duration = 0.65f;

        private float elapsed;
        private Color baseRingColor;
        private Color baseFillColor;
        private float targetDiameter;

        public void Initialize(float radius, Color color)
        {
            targetDiameter = radius * 2f;
            transform.localScale = Vector3.one * targetDiameter;

            baseRingColor = new Color(color.r, color.g, color.b, 0.95f);
            baseFillColor = new Color(color.r, color.g, color.b, 0.38f);

            if (ringRenderer != null) ringRenderer.color = baseRingColor;
            if (fillRenderer != null) fillRenderer.color = baseFillColor;
            elapsed = 0f;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
            float fade = 1f - t;

            // Subtle expansion pulse while keeping initial diameter equal to exact spell radius
            float scaleMult = 0.92f + 0.08f * Mathf.Sin(t * Mathf.PI * 0.5f);
            transform.localScale = Vector3.one * (targetDiameter * scaleMult);

            if (ringRenderer != null)
            {
                ringRenderer.color = new Color(baseRingColor.r, baseRingColor.g, baseRingColor.b, baseRingColor.a * fade);
            }

            if (fillRenderer != null)
            {
                fillRenderer.color = new Color(baseFillColor.r, baseFillColor.g, baseFillColor.b, baseFillColor.a * fade);
            }

            if (elapsed >= duration)
            {
                Destroy(gameObject);
            }
        }
    }
}
