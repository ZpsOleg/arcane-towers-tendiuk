using System.Collections.Generic;
using ArcaneTowers.Core;
using ArcaneTowers.Data;
using ArcaneTowers.Gameplay;
using UnityEngine;

namespace ArcaneTowers.Systems
{
    /// <summary>
    /// Tactical AI opponent using its own EnergySystem and CardDeck under identical rules:
    /// - Assesses enemy threats per lane (including air threats requiring anti-air counters).
    /// - Targets Fireball at enemy unit clusters or low-HP towers; casts Heal on wounded allied groups.
    /// - Pushes the weaker Player lane when on offense and occasionally saves energy for high-cost cards.
    /// </summary>
    public class AIController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchManager matchManager;
        [SerializeField] private EnergySystem aiEnergy;
        [SerializeField] private CardDeck aiDeck;
        [SerializeField] private UnitSpawner unitSpawner;
        [SerializeField] private SpellCaster spellCaster;

        [Header("AI Pacing")]
        [SerializeField] private bool isActive = true;
        [SerializeField] private float initialDelay = 1.5f;
        [SerializeField] private float minDecisionInterval = 1.8f;
        [SerializeField] private float maxDecisionInterval = 3.0f;

        private float decisionTimer;
        private int actionsTaken;

        public int ActionsTaken => actionsTaken;

        private void Awake()
        {
            decisionTimer = initialDelay;
        }

        private void Update()
        {
            if (!isActive || (matchManager != null && !matchManager.IsMatchPlaying))
            {
                return;
            }

            decisionTimer -= Time.deltaTime;
            if (decisionTimer <= 0f)
            {
                TryExecuteDecision();
                float paceScale = aiEnergy != null && aiEnergy.IsDoubleRegen ? 0.72f : 1f;
                decisionTimer = Random.Range(minDecisionInterval, maxDecisionInterval) * paceScale;
            }
        }

        public void SetActive(bool active)
        {
            isActive = active;
        }

        public bool TryExecuteDecision()
        {
            if (aiEnergy == null || aiDeck == null || unitSpawner == null)
            {
                return false;
            }

            List<int> playableSlots = new List<int>(CardDeck.HandSize);
            bool hasExpensiveUnitInHand = false;
            for (int i = 0; i < CardDeck.HandSize; i++)
            {
                CardData c = aiDeck.GetHandCard(i);
                if (c != null && c.energyCost >= 5)
                {
                    hasExpensiveUnitInHand = true;
                }

                if (aiDeck.CanPlaySlot(i, aiEnergy))
                {
                    playableSlots.Add(i);
                }
            }

            if (playableSlots.Count == 0)
            {
                return false;
            }

            EvaluateBattlefield(
                out float leftThreat,
                out float rightThreat,
                out bool leftAirThreat,
                out bool rightAirThreat,
                out float playerLeftTowerHp,
                out float playerRightTowerHp);

            bool underThreat = leftThreat > 0.5f || rightThreat > 0.5f;

            // Occasionally save energy for a 5-cost Golem push when safe and below 5 energy
            if (!underThreat && hasExpensiveUnitInHand && aiEnergy.CurrentEnergy < 5f && Random.value < 0.35f)
            {
                return false;
            }

            LaneId preferredLane = ChooseTacticalLane(leftThreat, rightThreat, playerLeftTowerHp, playerRightTowerHp);
            bool laneHasAirThreat = preferredLane == LaneId.Left ? leftAirThreat : rightAirThreat;
            float laneThreat = preferredLane == LaneId.Left ? leftThreat : rightThreat;

            int bestSlot = -1;
            float bestScore = float.NegativeInfinity;
            Vector3 bestSpellPos = Vector3.zero;

            for (int i = 0; i < playableSlots.Count; i++)
            {
                int slot = playableSlots[i];
                CardData card = aiDeck.GetHandCard(slot);
                if (card == null) continue;

                float score = 0f;
                Vector3 candidateSpellPos = Vector3.zero;

                if (card.cardType == CardType.Unit && card.unitData != null)
                {
                    score = ScoreUnitCard(card.unitData, laneThreat, laneHasAirThreat);
                }
                else if (card.cardType == CardType.Spell && card.spellData != null && spellCaster != null)
                {
                    if (!TryFindBestSpellTarget(card.spellData, out candidateSpellPos, out score))
                    {
                        continue;
                    }
                }
                else
                {
                    continue;
                }

                // Small random tie-breaker so AI stays varied and unpredictable
                score += Random.Range(0f, 0.35f);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestSlot = slot;
                    bestSpellPos = candidateSpellPos;
                }
            }

            if (bestSlot < 0)
            {
                return false;
            }

            CardData chosenCard = aiDeck.GetHandCard(bestSlot);
            if (chosenCard == null)
            {
                return false;
            }

            if (chosenCard.cardType == CardType.Unit && chosenCard.unitData != null)
            {
                LaneWaypoints lane = unitSpawner.GetLane(preferredLane);
                Vector3 spawnPos = unitSpawner.GetRandomSpawnPointInLane(Team.AI, preferredLane);

                if (aiDeck.TryPlayCard(bestSlot, aiEnergy, out CardData played))
                {
                    unitSpawner.SpawnUnit(played.unitData, Team.AI, lane, spawnPos);
                    actionsTaken++;
                    return true;
                }
            }
            else if (chosenCard.cardType == CardType.Spell && chosenCard.spellData != null && spellCaster != null)
            {
                if (aiDeck.TryPlayCard(bestSlot, aiEnergy, out CardData played))
                {
                    spellCaster.CastSpell(played.spellData, Team.AI, bestSpellPos);
                    actionsTaken++;
                    return true;
                }
            }

            return false;
        }

        private static void EvaluateBattlefield(
            out float leftThreat,
            out float rightThreat,
            out bool leftAirThreat,
            out bool rightAirThreat,
            out float playerLeftTowerHp,
            out float playerRightTowerHp)
        {
            leftThreat = 0f;
            rightThreat = 0f;
            leftAirThreat = false;
            rightAirThreat = false;
            playerLeftTowerHp = 0f;
            playerRightTowerHp = 0f;

            IReadOnlyList<ITargetable> targets = TargetingUtility.AllActiveTargets;
            for (int i = 0; i < targets.Count; i++)
            {
                ITargetable t = targets[i];
                if (t == null || (t is Object u && u == null) || !t.IsAlive || t.Team != Team.Player)
                {
                    continue;
                }

                if (t.Domain == UnitDomain.Building)
                {
                    if (t is Building b && b.BuildingType == BuildingType.DefenseTower && b.Health != null)
                    {
                        if (b.LaneId == LaneId.Left) playerLeftTowerHp = b.Health.CurrentHealth;
                        else if (b.LaneId == LaneId.Right) playerRightTowerHp = b.Health.CurrentHealth;
                    }
                    continue;
                }

                // Player units advancing into upper arena (Y > -1.0) create urgent lane threat
                Vector3 pos = t.Position;
                float urgency = pos.y > 0f ? 2.0f : (pos.y > -1.2f ? 1.1f : 0.4f);
                float hpWeight = t.Health != null ? Mathf.Clamp(t.Health.CurrentHealth / 500f, 0.5f, 3.0f) : 1f;
                float threatValue = urgency * hpWeight;

                if (pos.x < 0f)
                {
                    leftThreat += threatValue;
                    if (t.Domain == UnitDomain.Air) leftAirThreat = true;
                }
                else
                {
                    rightThreat += threatValue;
                    if (t.Domain == UnitDomain.Air) rightAirThreat = true;
                }
            }
        }

        private static LaneId ChooseTacticalLane(
            float leftThreat,
            float rightThreat,
            float playerLeftTowerHp,
            float playerRightTowerHp)
        {
            // Defend whichever lane has the stronger incoming Player push
            if (leftThreat > 0.5f || rightThreat > 0.5f)
            {
                if (Mathf.Abs(leftThreat - rightThreat) > 0.25f)
                {
                    return leftThreat > rightThreat ? LaneId.Left : LaneId.Right;
                }
            }

            // Otherwise attack the Player lane with the weaker (or destroyed) tower
            if (Mathf.Abs(playerLeftTowerHp - playerRightTowerHp) > 120f)
            {
                return playerLeftTowerHp < playerRightTowerHp ? LaneId.Left : LaneId.Right;
            }

            return Random.value < 0.5f ? LaneId.Left : LaneId.Right;
        }

        private static float ScoreUnitCard(UnitData data, float laneThreat, bool laneHasAirThreat)
        {
            float score = 2.0f;
            bool canHitAir = (data.allowedTargets & TargetTypeMask.Air) != 0;
            bool buildingOnly = data.allowedTargets == TargetTypeMask.Building;

            if (laneHasAirThreat)
            {
                score += canHitAir ? 3.2f : -1.2f;
            }
            else if (laneThreat > 1.2f)
            {
                // Defending against ground enemies: prefer combat units over building-only Golem
                score += buildingOnly ? 0.3f : 2.1f;
            }
            else
            {
                // On offense: Golem tank push and Drone flank are high value
                score += buildingOnly ? 2.4f : 1.4f;
                if (data.domain == UnitDomain.Air) score += 0.6f;
            }

            return score;
        }

        private static bool TryFindBestSpellTarget(SpellData spell, out Vector3 bestPos, out float bestScore)
        {
            IReadOnlyList<ITargetable> targets = TargetingUtility.AllActiveTargets;
            float radiusSqr = spell.radius * spell.radius;
            bestPos = Vector3.zero;
            bestScore = float.NegativeInfinity;

            if (spell.effectType == SpellEffectType.DamageEnemies)
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    ITargetable anchor = targets[i];
                    if (anchor == null || (anchor is Object u && u == null) || !anchor.IsAlive || anchor.Team != Team.Player)
                    {
                        continue;
                    }

                    int unitsHit = 0;
                    bool hitsBuilding = false;
                    bool finishesBuilding = false;
                    float totalDamageValue = 0f;

                    for (int j = 0; j < targets.Count; j++)
                    {
                        ITargetable other = targets[j];
                        if (other == null || (other is Object u2 && u2 == null) || !other.IsAlive || other.Team != Team.Player)
                        {
                            continue;
                        }

                        Vector3 d = other.Position - anchor.Position;
                        d.z = 0f;
                        if (d.sqrMagnitude > radiusSqr) continue;

                        if (other.Domain == UnitDomain.Building)
                        {
                            if (!spell.affectsBuildings) continue;
                            hitsBuilding = true;
                            if (other.Health != null && other.Health.CurrentHealth <= spell.effectValue + 40f)
                            {
                                finishesBuilding = true;
                            }
                            totalDamageValue += 0.9f;
                        }
                        else
                        {
                            unitsHit++;
                            totalDamageValue += 2.2f;
                        }
                    }

                    // Cast Fireball if it hits >= 2 units, a unit + building, finishes a building, or a threatened Drone
                    if (unitsHit >= 2 || (unitsHit >= 1 && hitsBuilding) || finishesBuilding ||
                        (unitsHit == 1 && anchor.Domain == UnitDomain.Air))
                    {
                        float score = totalDamageValue + (finishesBuilding ? 5.0f : 0f);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestPos = anchor.Position;
                        }
                    }
                }

                return bestScore > 0f;
            }

            if (spell.effectType == SpellEffectType.TeslaPulse)
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    ITargetable anchor = targets[i];
                    if (anchor == null || (anchor is Object u && u == null) || !anchor.IsAlive || anchor.Team != Team.Player)
                    {
                        continue;
                    }

                    int unitsHit = 0;
                    bool hitsTank = false;
                    bool hitsTower = false;
                    float scoreVal = 0f;

                    for (int j = 0; j < targets.Count; j++)
                    {
                        ITargetable other = targets[j];
                        if (other == null || (other is Object u2 && u2 == null) || !other.IsAlive || other.Team != Team.Player)
                        {
                            continue;
                        }

                        Vector3 d = other.Position - anchor.Position;
                        d.z = 0f;
                        if (d.sqrMagnitude > radiusSqr) continue;

                        if (other.Domain == UnitDomain.Building)
                        {
                            hitsTower = true;
                            scoreVal += 1.2f;
                        }
                        else
                        {
                            unitsHit++;
                            if (other.Health != null && other.Health.MaxHealth >= 1000f) hitsTank = true;
                            scoreVal += 2.1f;
                        }
                    }

                    if (unitsHit >= 2 || hitsTank || (unitsHit >= 1 && hitsTower))
                    {
                        if (scoreVal > bestScore)
                        {
                            bestScore = scoreVal;
                            bestPos = anchor.Position;
                        }
                    }
                }

                return bestScore > 0f;
            }

            if (spell.effectType == SpellEffectType.HealAllies)
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    ITargetable anchor = targets[i];
                    if (anchor == null || (anchor is Object u && u == null) || !anchor.IsAlive ||
                        anchor.Team != Team.AI || anchor.Domain == UnitDomain.Building)
                    {
                        continue;
                    }

                    float totalHealPotential = 0f;
                    int woundedCount = 0;

                    for (int j = 0; j < targets.Count; j++)
                    {
                        ITargetable other = targets[j];
                        if (other == null || (other is Object u2 && u2 == null) || !other.IsAlive ||
                            other.Team != Team.AI || other.Domain == UnitDomain.Building || other.Health == null)
                        {
                            continue;
                        }

                        Vector3 d = other.Position - anchor.Position;
                        d.z = 0f;
                        if (d.sqrMagnitude > radiusSqr) continue;

                        float missing = other.Health.MaxHealth - other.Health.CurrentHealth;
                        if (missing >= 50f)
                        {
                            woundedCount++;
                            totalHealPotential += Mathf.Min(missing, spell.effectValue);
                        }
                    }

                    if (woundedCount >= 1 && totalHealPotential >= 130f)
                    {
                        float score = 1.6f + (totalHealPotential / 120f);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestPos = anchor.Position;
                        }
                    }
                }

                return bestScore > 0f;
            }

            return false;
        }
    }
}
