using System.Collections.Generic;
using ArcaneTowers.Audio;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.Systems;
using UnityEngine;

namespace ArcaneTowers.Gameplay
{
    /// <summary>
    /// Executes area spells:
    /// - Steam Engine ("Паровий двигун"): 1.5s spinning gear heat-up, then AoE damage to enemy units & buildings.
    /// - Tesla Pulse ("Тесла імпульс"): 1.0s turquoise charge, then 20% max-HP damage + 2s stun to enemy units,
    ///   and 0 damage + 2s attack stun to enemy buildings.
    /// - Heal ("Лікування"): instant AoE heal to allied units.
    /// </summary>
    public class SpellCaster : MonoBehaviour
    {
        [SerializeField] private SpellEffectVisual spellVisualPrefab;
        [SerializeField] private DelayedSpellZone delayedFireballZonePrefab;

        public int CastSpell(SpellData spell, Team casterTeam, Vector3 worldPosition)
        {
            if (spell == null)
            {
                return 0;
            }

            worldPosition.z = 0f;

            // Delayed telegraph spells (Steam Engine 1.5s gear, Tesla Pulse 1.0s turquoise charge)
            if (spell.castDelay > 0.01f &&
                (spell.effectType == SpellEffectType.DamageEnemies || spell.effectType == SpellEffectType.TeslaPulse))
            {
                SpawnDelayedZone(spell, casterTeam, worldPosition);
                return 0;
            }

            return ExecuteSpellEffect(spell, casterTeam, worldPosition);
        }

        private void SpawnDelayedZone(SpellData spell, Team casterTeam, Vector3 worldPosition)
        {
            DelayedSpellZone zone;
            if (delayedFireballZonePrefab != null)
            {
                zone = Instantiate(delayedFireballZonePrefab, worldPosition, Quaternion.identity);
            }
            else
            {
                GameObject fallback = new GameObject("DelayedSpellZone");
                fallback.transform.position = worldPosition;
                zone = fallback.AddComponent<DelayedSpellZone>();
            }

            zone.Initialize(spell.radius, spell.castDelay, spell.effectType, () => ExecuteSpellEffect(spell, casterTeam, worldPosition));
        }

        public int ExecuteSpellEffect(SpellData spell, Team casterTeam, Vector3 worldPosition)
        {
            if (spell == null)
            {
                return 0;
            }

            worldPosition.z = 0f;
            int affectedCount = 0;
            float radiusSqr = spell.radius * spell.radius;

            // Copy snapshot because taking damage can kill targets and mutate TargetingUtility list
            IReadOnlyList<ITargetable> active = TargetingUtility.AllActiveTargets;
            List<ITargetable> snapshot = new List<ITargetable>(active.Count);
            for (int i = 0; i < active.Count; i++)
            {
                snapshot.Add(active[i]);
            }

            for (int i = 0; i < snapshot.Count; i++)
            {
                ITargetable target = snapshot[i];
                if (target == null || (target is Object unityObj && unityObj == null) || !target.IsAlive)
                {
                    continue;
                }

                Vector3 delta = target.Position - worldPosition;
                delta.z = 0f;
                if (delta.sqrMagnitude > radiusSqr)
                {
                    continue;
                }

                if (spell.effectType == SpellEffectType.DamageEnemies)
                {
                    if (!spell.affectsBuildings && target.Domain == UnitDomain.Building)
                    {
                        continue;
                    }

                    if (target.Team != casterTeam && target.Health != null)
                    {
                        target.Health.TakeDamage(spell.effectValue);
                        affectedCount++;
                    }
                }
                else if (spell.effectType == SpellEffectType.TeslaPulse)
                {
                    if (target.Team == casterTeam)
                    {
                        continue;
                    }

                    if (target.Domain == UnitDomain.Building)
                    {
                        // Buildings take 0 damage, but are stunned (stopped from attacking) for stunDuration
                        if (target is Building building)
                        {
                            building.ApplyStun(spell.stunDuration);
                            affectedCount++;
                        }
                    }
                    else
                    {
                        // Enemy units take % max HP damage (20%) AND are stunned for stunDuration (2s)
                        if (target.Health != null && spell.percentMaxHealthDamage > 0f)
                        {
                            float dmg = target.Health.MaxHealth * spell.percentMaxHealthDamage;
                            target.Health.TakeDamage(dmg);
                        }

                        if (target.IsAlive && target is Unit unit)
                        {
                            unit.ApplyStun(spell.stunDuration);
                        }

                        affectedCount++;
                    }
                }
                else if (spell.effectType == SpellEffectType.HealAllies)
                {
                    if (!spell.affectsBuildings && target.Domain == UnitDomain.Building)
                    {
                        continue;
                    }

                    if (target.Team == casterTeam && target.Health != null)
                    {
                        target.Health.Heal(spell.effectValue);
                        affectedCount++;
                    }
                }
            }

            if (spellVisualPrefab != null)
            {
                SpellEffectVisual vfx = Instantiate(spellVisualPrefab, worldPosition, Quaternion.identity);
                vfx.Initialize(spell.radius, spell.effectColor);
            }

            if (spell.effectType == SpellEffectType.DamageEnemies)
            {
                VFXManager.Instance?.PlayFireballBurst(worldPosition, spell.radius);
                AudioManager.Instance?.PlaySfx(SfxType.Fireball);
            }
            else if (spell.effectType == SpellEffectType.TeslaPulse)
            {
                VFXManager.Instance?.PlayTeslaPulseBurst(worldPosition, spell.radius);
                AudioManager.Instance?.PlaySfx(SfxType.TeslaPulse);
            }
            else
            {
                VFXManager.Instance?.PlayHealBurst(worldPosition, spell.radius);
                AudioManager.Instance?.PlaySfx(SfxType.Heal);
            }

            return affectedCount;
        }
    }
}
