using ArcaneTowers.Core;
using ArcaneTowers.Gameplay;
using UnityEngine;

namespace ArcaneTowers.UI
{
    public class WorldHealthBar : MonoBehaviour
    {
        [SerializeField] private Transform fillTransform;
        [SerializeField] private SpriteRenderer fillRenderer;
        [SerializeField] private GameObject barRoot;
        [SerializeField] private TextMesh hpValueText;
        [SerializeField] private Color playerFillColor = new Color(0f, 0.71f, 0.85f, 1f);
        [SerializeField] private Color aiFillColor = new Color(0.90f, 0.22f, 0.27f, 1f);
        [SerializeField] private Color lowHealthColor = new Color(0.96f, 0.76f, 0.28f, 1f);
        [SerializeField] private float fullFillWidth = 1f;

        private Health boundHealth;
        private Color baseTeamColor;

        private void Awake()
        {
            if (fillTransform != null && fullFillWidth <= 0f)
            {
                fullFillWidth = fillTransform.localScale.x;
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }

        public void Bind(Health health, Team team)
        {
            Unbind();

            boundHealth = health;
            baseTeamColor = team == Team.Player ? playerFillColor : aiFillColor;

            if (boundHealth != null)
            {
                boundHealth.OnHealthChanged += HandleHealthChanged;
                HandleHealthChanged(boundHealth.CurrentHealth, boundHealth.MaxHealth);
            }
        }

        private void Unbind()
        {
            if (boundHealth != null)
            {
                boundHealth.OnHealthChanged -= HandleHealthChanged;
                boundHealth = null;
            }
        }

        private void HandleHealthChanged(float current, float max)
        {
            bool visible = current > 0f;
            if (barRoot != null)
            {
                barRoot.SetActive(visible);
            }

            if (!visible || fillTransform == null)
            {
                return;
            }

            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            Vector3 scale = fillTransform.localScale;
            scale.x = fullFillWidth * ratio;
            fillTransform.localScale = scale;

            Vector3 localPos = fillTransform.localPosition;
            localPos.x = -0.5f * fullFillWidth * (1f - ratio);
            fillTransform.localPosition = localPos;

            if (fillRenderer != null)
            {
                fillRenderer.color = ratio <= 0.3f ? lowHealthColor : baseTeamColor;
            }

            if (hpValueText != null)
            {
                hpValueText.text = Mathf.CeilToInt(current).ToString();
            }
        }
    }
}
