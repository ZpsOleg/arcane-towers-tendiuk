using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Systems;
using UnityEngine;

namespace ArcaneTowers.Gameplay
{
    [RequireComponent(typeof(Building))]
    public class BuildingCombat : MonoBehaviour
    {
        [Header("Combat Stats")]
        [SerializeField] private float damage = 90f;
        [SerializeField] private float attackRange = 4.2f;
        [SerializeField] private float attackCooldown = 0.9f;
        [SerializeField] private TargetTypeMask allowedTargets = TargetTypeMask.GroundAndAir;

        [Header("References")]
        [SerializeField] private Building building;
        [SerializeField] private Transform firePoint;
        [SerializeField] private Transform turretVisual;
        [SerializeField] private Projectile projectilePrefab;

        [Header("Visuals")]
        [SerializeField] private Color playerBoltColor = new Color(0f, 0.85f, 1f, 1f);
        [SerializeField] private Color aiBoltColor = new Color(1f, 0.3f, 0.35f, 1f);

        private float cooldownTimer;
        private ITargetable currentTarget;

        public float Damage => damage;
        public float AttackRange => attackRange;
        public float AttackCooldown => attackCooldown;
        public TargetTypeMask AllowedTargets => allowedTargets;
        public ITargetable CurrentTarget => currentTarget;

        private void Awake()
        {
            if (building == null)
            {
                building = GetComponent<Building>();
            }
        }

        private void Update()
        {
            if (building == null || !building.IsAlive || building.IsStunned)
            {
                currentTarget = null;
                return;
            }

            if (cooldownTimer > 0f)
            {
                cooldownTimer -= Time.deltaTime;
            }

            Vector3 rangeOrigin = building.Position;
            Vector3 muzzleOrigin = firePoint != null ? firePoint.position : rangeOrigin;
            currentTarget = TargetingUtility.FindNearestValidTarget(
                rangeOrigin,
                attackRange,
                building.Team,
                allowedTargets);

            if (currentTarget == null)
            {
                return;
            }

            AimTurret(muzzleOrigin, currentTarget.Position);

            if (cooldownTimer <= 0f)
            {
                FireAt(muzzleOrigin, currentTarget);
                cooldownTimer = attackCooldown;
            }
        }

        private void AimTurret(Vector3 origin, Vector3 targetPos)
        {
            if (turretVisual == null)
            {
                return;
            }

            Vector3 dir = targetPos - origin;
            dir.z = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                turretVisual.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void FireAt(Vector3 origin, ITargetable target)
        {
            if (target == null || !target.IsAlive || target.Team == building.Team)
            {
                return;
            }

            Color tint = building.Team == Team.Player ? playerBoltColor : aiBoltColor;
            if (projectilePrefab != null)
            {
                Projectile bolt = Instantiate(projectilePrefab, origin, Quaternion.identity);
                bolt.Initialize(target, damage, building.Team, tint);
            }
            else if (target.Health != null)
            {
                target.Health.TakeDamage(damage);
            }

            VFXManager.Instance?.PlayMuzzleFlash(origin, tint);
            AudioManager.Instance?.PlaySfx(SfxType.TowerShot);
        }

        public void ConfigureStats(float newDamage, float newRange, float newCooldown, Projectile boltPrefab)
        {
            damage = newDamage;
            attackRange = newRange;
            attackCooldown = newCooldown;
            if (boltPrefab != null)
            {
                projectilePrefab = boltPrefab;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = building != null ? building.Position : transform.position;
            Gizmos.color = new Color(0.88f, 0.69f, 0.36f, 0.55f);
            Gizmos.DrawWireSphere(origin, attackRange);
        }
    }
}
