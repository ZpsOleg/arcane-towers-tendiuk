using System;
using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Systems;
using ArcaneTowers.UI;
using UnityEngine;

namespace ArcaneTowers.Gameplay
{
    [RequireComponent(typeof(Health))]
    public class Building : MonoBehaviour, ITargetable
    {
        [Header("Identity")]
        [SerializeField] private Team team = Team.Player;
        [SerializeField] private BuildingType buildingType = BuildingType.DefenseTower;
        [SerializeField] private LaneId laneId = LaneId.Left;

        [Header("References")]
        [SerializeField] private Health health;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer coreRenderer;
        [SerializeField] private WorldHealthBar healthBar;
        [SerializeField] private GameObject intactVisuals;
        [SerializeField] private GameObject damagedVisuals;
        [SerializeField] private ParticleSystem damagedSmokeParticles;
        [SerializeField] private GameObject ruinedVisuals;

        [Header("Damage Feedback")]
        [SerializeField] private float damageFlashDuration = 0.12f;
        [SerializeField] private Color damageFlashColor = new Color(1f, 0.78f, 0.45f, 1f);

        private Color originalBodyColor = Color.white;
        private float flashTimer;
        private float stunTimer;

        public Team Team => team;
        public BuildingType BuildingType => buildingType;
        public LaneId LaneId => laneId;
        public UnitDomain Domain => UnitDomain.Building;
        public bool IsAlive => health != null && health.IsAlive;
        public bool IsStunned => stunTimer > 0f;
        public Vector3 Position => transform.position;
        public float BodyRadius => buildingType == BuildingType.MainFortress ? 0.85f : 0.58f;
        public Health Health => health;
        public Transform Transform => transform;

        public static event Action<Building> OnAnyBuildingDestroyed;
        public event Action<Building> OnDestroyed;

        private void Awake()
        {
            if (health == null)
            {
                health = GetComponent<Health>();
            }

            if (bodyRenderer != null)
            {
                originalBodyColor = bodyRenderer.color;
            }

            ApplyVisualState(true);
        }

        private void OnEnable()
        {
            TargetingUtility.Register(this);

            if (health != null)
            {
                health.OnDamaged += HandleDamaged;
                health.OnDied += HandleDied;

                if (healthBar != null)
                {
                    healthBar.Bind(health, team);
                }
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
                        float pulse = 0.50f + 0.28f * Mathf.Sin(Time.time * 26f);
                        bodyRenderer.color = Color.Lerp(originalBodyColor, new Color(0.18f, 0.96f, 0.92f, 1f), pulse);
                    }
                    else
                    {
                        bodyRenderer.color = originalBodyColor;
                    }
                }
                return;
            }

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f && bodyRenderer != null)
                {
                    bodyRenderer.color = originalBodyColor;
                }
            }
        }

        public void ApplyStun(float duration)
        {
            if (duration <= 0f || !IsAlive) return;
            stunTimer = Mathf.Max(stunTimer, duration);
        }

        public void Configure(Team newTeam, BuildingType newType, LaneId newLane, float maxHp)
        {
            team = newTeam;
            buildingType = newType;
            laneId = newLane;

            if (health == null)
            {
                health = GetComponent<Health>();
            }

            health.Initialize(maxHp);

            if (healthBar != null)
            {
                healthBar.Bind(health, team);
            }
        }

        private void HandleDamaged(float _)
        {
            if (bodyRenderer != null)
            {
                bodyRenderer.color = damageFlashColor;
                flashTimer = damageFlashDuration;
            }

            if (damagedVisuals != null && health != null && health.IsAlive)
            {
                bool showDamage = health.NormalizedHealth <= 0.55f;
                damagedVisuals.SetActive(showDamage);
                if (damagedSmokeParticles != null)
                {
                    if (showDamage && !damagedSmokeParticles.isPlaying) damagedSmokeParticles.Play();
                    else if (!showDamage && damagedSmokeParticles.isPlaying) damagedSmokeParticles.Stop();
                }
            }
        }

        private void HandleDied()
        {
            TargetingUtility.Unregister(this);
            ApplyVisualState(false);

            VFXManager.Instance?.PlayBuildingDestroyEffect(Position);
            AudioManager.Instance?.PlaySfx(SfxType.TowerDestroy);

            OnDestroyed?.Invoke(this);
            OnAnyBuildingDestroyed?.Invoke(this);
        }

        private void ApplyVisualState(bool intact)
        {
            if (intactVisuals != null)
            {
                intactVisuals.SetActive(intact);
            }

            if (damagedVisuals != null)
            {
                damagedVisuals.SetActive(false);
            }

            if (damagedSmokeParticles != null)
            {
                damagedSmokeParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (ruinedVisuals != null)
            {
                ruinedVisuals.SetActive(!intact);
            }

            if (coreRenderer != null)
            {
                coreRenderer.enabled = intact;
            }
        }
    }
}
