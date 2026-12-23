using UnityEngine;

namespace ArcaneTowers.Gameplay
{
    /// <summary>
    /// Lightweight continuous 2D visual animation for Steampunk clockwork parts:
    /// rotating gear rings, spinning drone rotors, and pulsing aether reactor cores.
    /// </summary>
    public class AmbientVisualAnimator : MonoBehaviour
    {
        [Header("Rotation")]
        [SerializeField] private float rotationDegreesPerSecond;

        [Header("Scale Pulse")]
        [SerializeField] private bool enablePulse;
        [SerializeField] private float pulseSpeed = 3f;
        [SerializeField] private float pulseAmplitude = 0.08f;

        private Vector3 baseScale;
        private float phase;

        private void Awake()
        {
            baseScale = transform.localScale;
            phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (Mathf.Abs(rotationDegreesPerSecond) > 0.01f)
            {
                transform.Rotate(0f, 0f, rotationDegreesPerSecond * Time.deltaTime);
            }

            if (enablePulse)
            {
                phase += Time.deltaTime * pulseSpeed;
                float s = 1f + Mathf.Sin(phase) * pulseAmplitude;
                transform.localScale = baseScale * s;
            }
        }
    }
}
