using System;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.Systems;
using ArcaneTowers.UI;
using UnityEngine;

namespace ArcaneTowers.Gameplay
{
    [RequireComponent(typeof(Health))]
    [RequireComponent(typeof(UnitMovement))]
    [RequireComponent(typeof(UnitCombat))]
    public class Unit : MonoBehaviour, ITargetable
    {
        [Header("Data & Team")]
        [SerializeField] private UnitData unitData;
        [SerializeField] private Team team = Team.Player;
        [SerializeField] private LaneId laneId = LaneId.Left;

        [Header("Components")]
        [SerializeField] private Health health;
        [SerializeField] private UnitMovement movement;
        [SerializeField] private UnitCombat combat;
        [SerializeField] private WorldHealthBar healthBar;

        [Header("Visuals")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer teamAccentRenderer;
        [SerializeField] private UnitSpriteAnimator spriteAnimator;
        [SerializeField] private Color playerAccentColor = new Color(0f, 0.71f, 0.85f, 1f);
        [SerializeField] private Color aiAccentColor = new Color(0.90f, 0.22f, 0.27f, 1f);
        [SerializeField] private Color damageFlashColor = new Color(1f, 0.78f, 0.45f, 1f);
        [SerializeField] private float damageFlashDuration = 0.1f;

        private Color baseBodyColor = Color.white;
        private float flashTimer;
        private float stunTimer;
        private float walkBobTime;
        private float attackPulseTimer;
        private Vector3 attackLungeDir;
        private Vector3 baseVisualLocalPos;
        private bool isInitialized;

        public UnitData Data => unitData;
        public Team Team => team;
        public LaneId LaneId => laneId;
        public UnitDomain Domain => unitData != null ? unitData.domain : UnitDomain.Ground;
        public bool IsAlive => health != null && health.IsAlive;
        public bool IsStunned => stunTimer > 0f;
        public Vector3 Position => transform.position;
        public float BodyRadius => unitData != null ? unitData.bodyRadius : 0.25f;
        public Health Health => health;
        public Transform Transform => transform;

        public event Action<Unit> OnDied;

        private void Awake()
        {
            if (health == null) health = GetComponent<Health>();
            if (movement == null) movement = GetComponent<UnitMovement>();
            if (combat == null) combat = GetComponent<UnitCombat>();

            if (visualRoot != null)
            {
                baseVisualLocalPos = visualRoot.localPosition;
            }

            if (bodyRenderer != null)
            {
                baseBodyColor = bodyRenderer.color;
            }
        }

        private void OnEnable()
        {
            TargetingUtility.Register(this);
            if (health != null)
            {
                health.OnDamaged += HandleDamaged;
                health.OnDied += HandleDied;
            }
        }

        private void OnDisable()
        {
            TargetingUtility.Unregister(this);
            if (health != null)
            {
                health.OnDamaged -= HandleDamaged;
                health.OnDied -= HandleDied;
            }
        }

        private void Update()
        {
            if (stunTimer > 0f)
            {
                stunTimer -= Time.deltaTime;
                if (bodyRenderer != null)
                {
                    if (stunTimer > 0f)
                    {
                        float pulse = 0.55f + 0.25f * Mathf.Sin(Time.time * 28f);
                        bodyRenderer.color = Color.Lerp(baseBodyColor, new Color(0.20f, 0.96f, 0.92f, 1f), pulse);
                    }
                    else
                    {
                        bodyRenderer.color = baseBodyColor;
                    }
                }
                return;
            }

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f && bodyRenderer != null)
                {
                    bodyRenderer.color = baseBodyColor;
                }
            }

            UpdateProceduralMotion();
        }

        public void ApplyStun(float duration)
        {
            if (duration <= 0f || !IsAlive) return;
            stunTimer = Mathf.Max(stunTimer, duration);
        }

        public void Initialize(UnitData data, Team newTeam, LaneWaypoints lane)
        {
            unitData = data;
            team = newTeam;
            laneId = lane != null ? lane.LaneId : LaneId.Left;

            if (health == null) health = GetComponent<Health>();
            if (movement == null) movement = GetComponent<UnitMovement>();
            if (combat == null) combat = GetComponent<UnitCombat>();

            if (unitData != null)
            {
                health.Initialize(unitData.maxHealth);
            }

            ApplyTeamVisuals();

            if (healthBar != null)
            {
                healthBar.Bind(health, team);
            }

            if (movement != null)
            {
                movement.Initialize(this, lane);
            }

            if (combat != null)
            {
                combat.Initialize(this, movement);
            }

            isInitialized = true;
            TargetingUtility.Register(this);
        }

        public void TriggerAttackVisual(Vector3 targetPosition)
        {
            attackPulseTimer = 0.22f;
            Vector3 dir = targetPosition - transform.position;
            dir.z = 0f;
            attackLungeDir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.up;
            FaceDirection(attackLungeDir);
            if (spriteAnimator != null)
            {
                spriteAnimator.TriggerAttack();
            }
        }

        public void FaceDirection(Vector3 dir)
        {
            if (bodyRenderer == null || dir.sqrMagnitude < 0.001f)
            {
                return;
            }

            // Keep illustrated 2.5D character portraits upright; subtly flip horizontally when moving left/right
            if (Mathf.Abs(dir.x) > 0.15f)
            {
                bodyRenderer.flipX = dir.x < 0f;
            }
        }

        private void ApplyTeamVisuals()
        {
            Color accent = team == Team.Player ? playerAccentColor : aiAccentColor;
            if (teamAccentRenderer != null)
            {
                teamAccentRenderer.color = accent;
            }

            if (bodyRenderer != null)
            {
                baseBodyColor = team == Team.Player
                    ? new Color(0.93f, 0.98f, 1f, 1f)
                    : new Color(1f, 0.89f, 0.90f, 1f);
                bodyRenderer.color = baseBodyColor;
            }
        }

        private void UpdateProceduralMotion()
        {
            if (visualRoot == null || !isInitialized)
            {
                return;
            }

            bool isMoving = movement != null && movement.IsMovingThisFrame;
            bool isAir = Domain == UnitDomain.Air;

            if (spriteAnimator != null)
            {
                spriteAnimator.Tick(isMoving, isAir, Time.deltaTime);
            }

            if (isAir)
            {
                walkBobTime += Time.deltaTime * 4.5f;
                float hover = Mathf.Sin(walkBobTime) * 0.06f;
                visualRoot.localPosition = baseVisualLocalPos + new Vector3(0f, hover, 0f);
            }
            else if (isMoving)
            {
                walkBobTime += Time.deltaTime * 9.5f;
                float bob = Mathf.Abs(Mathf.Sin(walkBobTime)) * 0.05f;
                visualRoot.localPosition = baseVisualLocalPos + new Vector3(0f, bob, 0f);
            }
            else
            {
                visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, baseVisualLocalPos, Time.deltaTime * 12f);
            }

            if (attackPulseTimer > 0f)
            {
                attackPulseTimer -= Time.deltaTime;
                float u = Mathf.Clamp01(attackPulseTimer / 0.18f);
                float pulse = Mathf.Sin(u * Mathf.PI);
                visualRoot.localScale = Vector3.one * (1f + pulse * 0.02f);
                float lungeDist = (unitData != null && unitData.IsRanged) ? -0.008f : 0.015f;
                visualRoot.localPosition += attackLungeDir * (pulse * lungeDist);
            }
            else
            {
                visualRoot.localScale = Vector3.one;
            }
        }

        private void HandleDamaged(float _)
        {
            if (bodyRenderer != null)
            {
                bodyRenderer.color = damageFlashColor;
                flashTimer = damageFlashDuration;
            }
        }

        private void HandleDied()
        {
            TargetingUtility.Unregister(this);
            OnDied?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
