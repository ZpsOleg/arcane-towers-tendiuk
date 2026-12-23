using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Gameplay
{
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float speed = 9.5f;
        [SerializeField] private float hitDistance = 0.25f;
        [SerializeField] private float maxLifetime = 3f;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private TrailRenderer trailRenderer;

        private ITargetable target;
        private Vector3 lastTargetPosition;
        private float damage;
        private Team ownerTeam;
        private Color boltColor = Color.white;
        private float elapsed;
        private bool initialized;

        public void Initialize(ITargetable targetEntity, float projectileDamage, Team team, Color tint)
        {
            target = targetEntity;
            damage = projectileDamage;
            ownerTeam = team;
            boltColor = tint;
            elapsed = 0f;
            initialized = true;

            if (IsTargetValidReference(target))
            {
                lastTargetPosition = target.Position;
            }
            else
            {
                lastTargetPosition = transform.position;
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = tint;
            }

            if (trailRenderer == null)
            {
                trailRenderer = GetComponent<TrailRenderer>();
            }

            if (trailRenderer != null)
            {
                trailRenderer.startColor = new Color(tint.r, tint.g, tint.b, 0.9f);
                trailRenderer.endColor = new Color(tint.r, tint.g, tint.b, 0f);
                trailRenderer.Clear();
            }
        }

        private void Update()
        {
            if (!initialized)
            {
                return;
            }

            elapsed += Time.deltaTime;
            if (elapsed >= maxLifetime)
            {
                Destroy(gameObject);
                return;
            }

            bool targetAlive = IsTargetValidReference(target) && target.IsAlive;
            if (targetAlive)
            {
                lastTargetPosition = target.Position;
            }

            Vector3 currentPos = transform.position;
            Vector3 toTarget = lastTargetPosition - currentPos;
            toTarget.z = 0f;

            float step = speed * Time.deltaTime;
            if (toTarget.sqrMagnitude <= Mathf.Max(hitDistance * hitDistance, step * step))
            {
                if (targetAlive && target.Team != ownerTeam && target.Health != null)
                {
                    target.Health.TakeDamage(damage);
                }

                VFXManager.Instance?.PlayHitEffect(lastTargetPosition, boltColor);
                Destroy(gameObject);
                return;
            }

            Vector3 dir = toTarget.normalized;
            transform.position = currentPos + dir * step;

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private static bool IsTargetValidReference(ITargetable candidate)
        {
            if (candidate == null)
            {
                return false;
            }

            if (candidate is UnityEngine.Object unityObj)
            {
                return unityObj != null;
            }

            return true;
        }
    }
}
