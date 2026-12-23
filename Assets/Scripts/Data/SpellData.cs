using UnityEngine;

namespace ArcaneTowers.Data
{
    public enum SpellEffectType
    {
        DamageEnemies = 0,
        HealAllies = 1,
        TeslaPulse = 2
    }

    [CreateAssetMenu(fileName = "SpellData", menuName = "Arcane Towers/Spell Data")]
    public class SpellData : ScriptableObject
    {
        [Header("Identity")]
        public string spellId = "fireball";
        public string displayName = "Вогняна куля";
        public Sprite icon;

        [Header("Designer Balance Parameters (Starter Values)")]
        public SpellEffectType effectType = SpellEffectType.DamageEnemies;
        [Min(0.5f)] public float radius = 1.26f;
        [Min(0f)] public float effectValue = 260f;
        [Range(0f, 1f)] public float percentMaxHealthDamage = 0f;
        [Min(0f)] public float stunDuration = 0f;
        [Min(0f)] public float castDelay = 0f;
        public bool affectsBuildings = true;
        public Color effectColor = new Color(1f, 0.45f, 0.15f, 1f);
    }
}
