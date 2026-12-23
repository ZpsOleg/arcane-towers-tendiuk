using ArcaneTowers.Core;
using ArcaneTowers.Gameplay;
using UnityEngine;

namespace ArcaneTowers.Data
{
    [CreateAssetMenu(fileName = "UnitData", menuName = "Arcane Towers/Unit Data")]
    public class UnitData : ScriptableObject
    {
        [Header("Identity")]
        public string unitId = "warrior";
        public string displayName = "Воїн";
        public Unit prefab;
        public Sprite icon;

        [Header("Designer Balance Parameters (Starter Values)")]
        [Min(1f)] public float maxHealth = 600f;
        [Min(0.1f)] public float moveSpeed = 1.55f;
        [Min(1f)] public float damage = 85f;
        [Min(0.2f)] public float attackRange = 0.75f;
        [Min(0.5f)] public float detectionRange = 3.2f;
        [Min(0.1f)] public float attackCooldown = 1.0f;

        [Header("Targeting Rules (Required by DOCX)")]
        public UnitDomain domain = UnitDomain.Ground;
        public TargetTypeMask allowedTargets = TargetTypeMask.GroundAndBuilding;

        [Header("Combat & Visuals")]
        public Projectile projectilePrefab;
        public float visualScale = 0.72f;
        public float bodyRadius = 0.25f;

        public bool IsRanged => projectilePrefab != null;
    }
}
