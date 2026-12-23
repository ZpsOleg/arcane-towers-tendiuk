using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Gameplay
{
    /// <summary>
    /// Central VFX spawner and subtle camera shake feedback for combat, spells, spawning, and tower destruction.
    /// </summary>
    public class VFXManager : MonoBehaviour
    {
        public static VFXManager Instance { get; private set; }

        [Header("Prefabs")]
        [SerializeField] private BurstVFX spawnVfxPrefab;
        [SerializeField] private BurstVFX hitVfxPrefab;
        [SerializeField] private BurstVFX destroyVfxPrefab;
        [SerializeField] private BurstVFX healBurstVfxPrefab;

        [Header("Camera Shake")]
        [SerializeField] private Transform cameraTransform;
        private Vector3 baseCameraPosition;
        private float shakeTimer;
        private float shakeMagnitude;

        [Header("Team Colors")]
        [SerializeField] private Color playerColor = new Color(0f, 0.85f, 1f, 1f);
        [SerializeField] private Color aiColor = new Color(1f, 0.32f, 0.36f, 1f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (cameraTransform != null)
            {
                baseCameraPosition = cameraTransform.position;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LateUpdate()
        {
            if (cameraTransform == null) return;

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                Vector2 offset = Random.insideUnitCircle * shakeMagnitude * Mathf.Clamp01(shakeTimer * 4f);
                cameraTransform.position = baseCameraPosition + new Vector3(offset.x, offset.y, 0f);
                if (shakeTimer <= 0f)
                {
                    cameraTransform.position = baseCameraPosition;
                }
            }
        }

        public void PlaySpawnEffect(Vector3 position, Team team)
        {
            SpawnBurst(spawnVfxPrefab, position, team == Team.Player ? playerColor : aiColor, 1.0f);
        }

        public void PlayMuzzleFlash(Vector3 position, Color color)
        {
            SpawnBurst(hitVfxPrefab, position, color, 0.55f);
        }

        public void PlayHitEffect(Vector3 position, Color color)
        {
            SpawnBurst(hitVfxPrefab, position, color, 0.85f);
        }

        public void PlayFireballBurst(Vector3 position, float radius)
        {
            SpawnBurst(destroyVfxPrefab, position, new Color(1f, 0.52f, 0.14f, 1f), radius * 0.65f);
            TriggerCameraShake(0.22f, 0.14f);
        }

        public void PlayTeslaPulseBurst(Vector3 position, float radius)
        {
            SpawnBurst(healBurstVfxPrefab, position, new Color(0.12f, 0.96f, 0.92f, 1f), radius * 0.68f);
            SpawnBurst(hitVfxPrefab, position, new Color(0.35f, 1f, 0.96f, 1f), radius * 0.95f);
            TriggerCameraShake(0.16f, 0.10f);
        }

        public void PlayHealBurst(Vector3 position, float radius)
        {
            SpawnBurst(healBurstVfxPrefab, position, new Color(0.45f, 1f, 0.78f, 1f), radius * 0.55f);
        }

        public void PlayBuildingDestroyEffect(Vector3 position)
        {
            SpawnBurst(destroyVfxPrefab, position, new Color(1f, 0.45f, 0.12f, 1f), 1.45f);
            TriggerCameraShake(0.32f, 0.22f);
        }

        public void TriggerCameraShake(float duration, float magnitude)
        {
            shakeTimer = Mathf.Max(shakeTimer, duration);
            shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
        }

        private static void SpawnBurst(BurstVFX prefab, Vector3 pos, Color tint, float scale)
        {
            if (prefab == null) return;
            pos.z = 0f;
            BurstVFX inst = Instantiate(prefab, pos, Quaternion.identity);
            inst.Initialize(tint, scale);
        }
    }
}
