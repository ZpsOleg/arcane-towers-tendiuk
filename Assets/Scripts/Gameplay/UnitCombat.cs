using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.Systems;
using UnityEngine;

namespace ArcaneTowers.Gameplay
{
    public class UnitCombat : MonoBehaviour
    {
        [SerializeField] private Color playerBoltColor = new Color(0f, 0.85f, 1f, 1f);
        [SerializeField] private Color aiBoltColor = new Color(1f, 0.3f, 0.35f, 1f);

        private Unit unit;
        private UnitMovement movement;
        private ITargetable currentTarget;
        private float cooldownTimer;

        public ITargetable CurrentTarget => currentTarget;

        public void Initialize(Unit owner, UnitMovement unitMovement)
        {
            unit = owner;
            movement = unitMovement;
            currentTarget = null;
            cooldownTimer = 0f;
        }

        private void Update()
        {
            if (unit == null || unit.Data == null || !unit.IsAlive)
            {
                return;
            }

            if (unit.IsStunned)
            {
                if (movement != null) movement.ResetFrameMoveState();
                return;
            }

            UnitData data = unit.Data;
            if (movement != null)
            {
                movement.ResetFrameMoveState();
            }

            if (cooldownTimer > 0f)
            {
                cooldownTimer -= Time.deltaTime;
            }

            // 1. Re-validate or find nearest valid enemy within detectionRange
            currentTarget = TargetingUtility.FindNearestValidTarget(
                unit.Position,
                data.detectionRange,
                unit.Team,
                data.allowedTargets);

            // 2. If no enemy in detectionRange, march along lane waypoints
            if (currentTarget == null)
            {
                if (movement != null)
                {
                    movement.AdvanceAlongWaypoints();
                }
                return;
            }

            // 3. Check effective attack distance (edge-to-edge using BodyRadius so melee doesn't overlap building centers)
            Vector3 delta = currentTarget.Position - unit.Position;
            delta.z = 0f;
            float distance = delta.magnitude;
            float effectiveRange = data.attackRange + currentTarget.BodyRadius;

            if (distance <= effectiveRange)
            {
                if (cooldownTimer <= 0f)
                {
                    PerformAttack(currentTarget, data);
                    cooldownTimer = data.attackCooldown;
                }
            }
            else if (movement != null)
            {
                movement.MoveTowards(currentTarget.Position);
            }
        }

        private void PerformAttack(ITargetable target, UnitData data)
        {
            if (target == null || !target.IsAlive || target.Team == unit.Team)
            {
                return;
            }

            unit.TriggerAttackVisual(target.Position);
            Color teamTint = unit.Team == Team.Player ? playerBoltColor : aiBoltColor;

            if (data.IsRanged && data.projectilePrefab != null)
            {
                Projectile bolt = Instantiate(data.projectilePrefab, unit.Position, Quaternion.identity);
                bolt.Initialize(target, data.damage, unit.Team, teamTint);
                VFXManager.Instance?.PlayMuzzleFlash(unit.Position, teamTint);
                AudioManager.Instance?.PlaySfx(SfxType.RangedShot);
            }
            else if (target.Health != null)
            {
                target.Health.TakeDamage(data.damage);
                VFXManager.Instance?.PlayHitEffect(target.Position, teamTint);
                AudioManager.Instance?.PlaySfx(SfxType.MeleeHit);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (unit == null || unit.Data == null) return;

            Gizmos.color = new Color(0f, 0.8f, 1f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, unit.Data.detectionRange);

            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.65f);
            Gizmos.DrawWireSphere(transform.position, unit.Data.attackRange);
        }
    }
}
